using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Azimuth
{
    // Native, OS-drawn dialogs for explicitly classified messages and confirmations.
    // The managed TaskDialog API is not available on .NET Framework 4.7.2.
    // https://learn.microsoft.com/windows/win32/api/commctrl/nf-commctrl-taskdialogindirect
    internal static class NativeTaskDialog
    {
        private const uint CommonOk = 0x0001;
        private const uint CommonYes = 0x0002;
        private const uint CommonNo = 0x0004;
        private const uint UseMainIconHandle = 0x0002;
        private const uint AllowCancellation = 0x0008;
        private const uint RelativeToParent = 0x1000;
        private const int IdOk = 1;
        private const int IdCancel = 2;
        private const int IdYes = 6;
        private const int IdNo = 7;

        [DllImport("comctl32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
        private static extern int TaskDialogIndirect([In] ref NativeTaskDialogConfig config,
            out int button, IntPtr radioButton, IntPtr verificationChecked);

        [DllImport("user32.dll", EntryPoint = "LoadIconW", ExactSpelling = true)]
        private static extern IntPtr LoadIcon(IntPtr instance, IntPtr resource);

        internal static DialogResult Show(IWin32Window owner, string text, string caption,
            MessageBoxButtons buttons, MessageBoxIcon icon,
            MessageBoxDefaultButton defaultButton = MessageBoxDefaultButton.Button1,
            string mainInstruction = null, uint width = 0)
        {
            // A completed native dialog (including No or cancellation) is never displayed again through the fallback.
			// Unsupported options retain their exact original MessageBox behavior.
            return Resolve(() => TryShowNative(owner, text, caption, buttons, icon, defaultButton, mainInstruction, width),
                () => MessageBox.Show(owner, BuildFallbackText(mainInstruction, text), caption, buttons, icon, defaultButton));
        }

        // Keep the instruction visible in the legacy fallback as well.
        internal static string BuildFallbackText(string mainInstruction, string text)
        {
            if (string.IsNullOrEmpty(mainInstruction)) return text;
            if (string.IsNullOrEmpty(text)) return mainInstruction;
            return mainInstruction + "\r\n\r\n" + text;
        }

        internal static DialogResult Resolve(Func<DialogResult?> native, Func<DialogResult> fallback)
        {
            DialogResult? result = native();
            return result.HasValue ? result.Value : fallback();
        }

        internal static DialogResult? TryShowNative(IWin32Window owner, string text, string caption,
            MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton defaultButton,
            string mainInstruction = null, uint width = 0)
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT || owner == null)
                return null;
            IntPtr parent = owner.Handle;
            if (parent == IntPtr.Zero) return null;

            try
            {
                // IDI_QUESTION is a shared system icon; it must not be destroyed.
                IntPtr questionIcon = icon == MessageBoxIcon.Question
                    ? LoadIcon(IntPtr.Zero, new IntPtr(32514)) : IntPtr.Zero;
                NativeTaskDialogConfig config;
                if (!TryBuildConfig(parent, text, caption, buttons, icon, defaultButton,
                    questionIcon, out config, mainInstruction, width)) return null;

                int button;
                int hr = TaskDialogIndirect(ref config, out button, IntPtr.Zero, IntPtr.Zero);
                if (hr < 0)
                {
                    Trace.TraceWarning("Native task dialog unavailable (HRESULT 0x{0:X8}).", hr);
                    return null;
                }
                return MapResult(buttons, button);
            }
            catch (DllNotFoundException ex) { Trace.TraceWarning("Native task dialog: {0}", ex.Message); }
            catch (EntryPointNotFoundException ex) { Trace.TraceWarning("Native task dialog: {0}", ex.Message); }
            catch (BadImageFormatException ex) { Trace.TraceWarning("Native task dialog: {0}", ex.Message); }
            catch (PlatformNotSupportedException ex) { Trace.TraceWarning("Native task dialog: {0}", ex.Message); }
            return null;
        }

        internal static bool TryBuildConfig(IntPtr parent, string text, string caption,
            MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton defaultButton,
            IntPtr questionIcon, out NativeTaskDialogConfig config,
            string mainInstruction = null, uint width = 0)
        {
            // Explicitly initialize the unused native fields. 
			// The common-button path needs no custom controls, callback, or resource module.
            config = new NativeTaskDialogConfig
            {
                Instance = IntPtr.Zero,
                MainInstruction = mainInstruction,
                ButtonCount = 0,
                Buttons = IntPtr.Zero,
                RadioButtonCount = 0,
                RadioButtons = IntPtr.Zero,
                DefaultRadioButton = 0,
                VerificationText = null,
                ExpandedInformation = null,
                ExpandedControlText = null,
                CollapsedControlText = null,
                FooterIcon = IntPtr.Zero,
                Footer = null,
                Callback = IntPtr.Zero,
                CallbackData = IntPtr.Zero,
                // Zero keeps native automatic sizing for ordinary messages. Nonzero values are dialog units.
                Width = width
            };
            if (buttons == MessageBoxButtons.OK && defaultButton == MessageBoxDefaultButton.Button1)
            {
                config.CommonButtons = CommonOk;
                config.DefaultButton = IdOk;
                config.Flags = AllowCancellation;
            }
            else if (buttons == MessageBoxButtons.YesNo &&
                (defaultButton == MessageBoxDefaultButton.Button1 || defaultButton == MessageBoxDefaultButton.Button2))
            {
                config.CommonButtons = CommonYes | CommonNo;
                config.DefaultButton = defaultButton == MessageBoxDefaultButton.Button2 ? IdNo : IdYes;
                // Match MessageBox Yes/No: no Escape or title-bar cancellation.
            }
            else return false;

            switch (icon)
            {
                case MessageBoxIcon.None: break;
                case MessageBoxIcon.Warning: config.MainIcon = new IntPtr(65535); break; // TD_WARNING_ICON
                case MessageBoxIcon.Error: config.MainIcon = new IntPtr(65534); break; // TD_ERROR_ICON
                case MessageBoxIcon.Information: config.MainIcon = new IntPtr(65533); break; // TD_INFORMATION_ICON
                case MessageBoxIcon.Question:
                    if (questionIcon == IntPtr.Zero) return false;
                    config.Flags |= UseMainIconHandle;
                    config.MainIcon = questionIcon;
                    break;
                default: return false;
            }
            config.Size = (uint)Marshal.SizeOf(typeof(NativeTaskDialogConfig));
            config.Parent = parent;
            config.Flags |= RelativeToParent;
            config.WindowTitle = caption ?? string.Empty;
            // Callers supply localized instructions explicitly; never infer them from the message.
            config.Content = text ?? string.Empty;
            return true;
        }

        internal static DialogResult MapResult(MessageBoxButtons buttons, int button)
        {
            if (buttons == MessageBoxButtons.YesNo)
            {
                if (button == IdYes) return DialogResult.Yes;
                if (button == IdNo) return DialogResult.No;
                // Unexpected native responses must never authorize an operation.
                return DialogResult.Cancel;
            }
            if (buttons == MessageBoxButtons.OK && (button == IdOk || button == IdCancel))
                return DialogResult.OK;
            return DialogResult.Cancel;
        }
    }
}
