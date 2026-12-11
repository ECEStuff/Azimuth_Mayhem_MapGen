using System;
using System.Runtime.InteropServices;

namespace Azimuth
{
    // Win32 TASKDIALOGCONFIG is byte-packed on both x86 and x64. Icon unions
    // and unused pointers remain pointer-sized; Unicode strings are marshalled
    // only for the duration of the synchronous call.
    // https://learn.microsoft.com/windows/win32/api/commctrl/ns-commctrl-taskdialogconfig
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 1)]
    internal struct NativeTaskDialogConfig
    {
        internal uint Size;
        internal IntPtr Parent;
        internal IntPtr Instance;
        internal uint Flags;
        internal uint CommonButtons;
        internal string WindowTitle;
        internal IntPtr MainIcon;
        internal string MainInstruction;
        internal string Content;
        internal uint ButtonCount;
        internal IntPtr Buttons;
        internal int DefaultButton;
        internal uint RadioButtonCount;
        internal IntPtr RadioButtons;
        internal int DefaultRadioButton;
        internal string VerificationText;
        internal string ExpandedInformation;
        internal string ExpandedControlText;
        internal string CollapsedControlText;
        internal IntPtr FooterIcon;
        internal string Footer;
        internal IntPtr Callback;
        internal IntPtr CallbackData;
        internal uint Width;
    }
}
