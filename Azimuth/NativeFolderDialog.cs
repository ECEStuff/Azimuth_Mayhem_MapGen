using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Azimuth
{
    // Uses the Windows Common Item Dialog directly, with the existing WinForms
    // folder browser as a compatibility fallback. No third-party dependency.
    // API reference: https://learn.microsoft.com/windows/win32/shell/common-file-dialog
    internal static class NativeFolderDialog
    {
        private static readonly Guid FileOpenDialogClass = new Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7");
        private const uint PickFolders = 0x00000020;
        private const uint ForceFileSystem = 0x00000040;
        private const uint NoChangeDir = 0x00000008;
        private const uint PathMustExist = 0x00000800;
        private const uint AllowMultiSelect = 0x00000200;
        private const uint FileSystemPath = 0x80058000; // SIGDN_FILESYSPATH
        private const int Cancelled = unchecked((int)0x800704C7); // ERROR_CANCELLED

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int SHCreateItemFromParsingName(
            [MarshalAs(UnmanagedType.LPWStr)] string path, IntPtr bindContext,
            ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IShellItem item);

        // Returns false on cancellation without changing the caller's settings.
        // The caller supplies its existing designer-owned legacy dialog.
        internal static bool TrySelect(IWin32Window owner, FolderBrowserDialog legacy,
            string initialFolder, out string selectedPath)
        {
            string start = ResolveInitialFolder(initialFolder);
            selectedPath = null;

            if (Environment.OSVersion.Platform == PlatformID.Win32NT)
            {
                try
                {
                    // Both success and cancellation are terminal outcomes.
                    return ShowNative(owner, start, out selectedPath);
                }
                catch (COMException ex) { Trace.TraceWarning("Native folder dialog: {0}", ex.Message); }
                catch (InvalidCastException ex) { Trace.TraceWarning("Native folder dialog: {0}", ex.Message); }
                catch (DllNotFoundException ex) { Trace.TraceWarning("Native folder dialog: {0}", ex.Message); }
                catch (EntryPointNotFoundException ex) { Trace.TraceWarning("Native folder dialog: {0}", ex.Message); }
                catch (NotSupportedException ex) { Trace.TraceWarning("Native folder dialog: {0}", ex.Message); }
                catch (NotImplementedException ex) { Trace.TraceWarning("Native folder dialog: {0}", ex.Message); }
            }

            return TrySelectLegacy(owner, legacy, start, out selectedPath);
        }

        internal static bool TrySelectLegacy(IWin32Window owner, FolderBrowserDialog legacy,
            string start, out string selectedPath)
        {
            // Do not let the shared legacy component remember another picker’s path.
            selectedPath = null;
            legacy.SelectedPath = start;
            if (legacy.ShowDialog(owner) != DialogResult.OK)
                return false;
            selectedPath = legacy.SelectedPath;
            return true;
        }

        // An empty result lets the Shell choose its default/last-used location.
        internal static string ResolveInitialFolder(string path)
        {
            if (!Directory.Exists(path)) return string.Empty;
            string full = Path.GetFullPath(path);
            string root = Path.GetPathRoot(full);
            return full.Length > root.Length
                ? full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                : full;
        }

        internal static bool IsCancellation(int hr)
        {
            return hr == Cancelled;
        }

        // Preserve HRESULTs instead of letting the runtime translate them into unrelated exception types. 
		// Every failed native operation can use the legacy fallback.
        private static void CheckResult(int hr)
        {
            if (hr < 0) throw new COMException("Native folder dialog operation failed.", hr);
        }

        private static bool ShowNative(IWin32Window owner, string start, out string selectedPath)
        {
            selectedPath = null;
            object instance = null;
            IShellItem initial = null;
            IShellItem result = null;
            IntPtr name = IntPtr.Zero;
            try
            {
                Type type = Type.GetTypeFromCLSID(FileOpenDialogClass, true);
                instance = Activator.CreateInstance(type);
                var dialog = (IFileDialog)instance;
                CheckResult(dialog.GetOptions(out uint options));
                CheckResult(dialog.SetOptions((options | PickFolders | ForceFileSystem | NoChangeDir | PathMustExist)
                    & ~AllowMultiSelect));

                if (!string.IsNullOrEmpty(start))
                {
                    Guid iid = typeof(IShellItem).GUID;
                    CheckResult(SHCreateItemFromParsingName(start, IntPtr.Zero, ref iid, out initial));
                    if (initial == null) throw new COMException("The starting folder could not be resolved.");
                    // SetFolder intentionally overrides the Shell's last-used folder.
                    // SetFileName would instead select the folder in its parent.
                    CheckResult(dialog.SetFolder(initial));
                }

                int hr = dialog.Show(owner == null ? IntPtr.Zero : owner.Handle);
                if (IsCancellation(hr)) return false;
                CheckResult(hr);
                CheckResult(dialog.GetResult(out result));
                if (result == null) throw new COMException("The folder dialog returned no item.");
                CheckResult(result.GetDisplayName(FileSystemPath, out name));
                string path = Marshal.PtrToStringUni(name);
                if (string.IsNullOrEmpty(path))
                    throw new COMException("The folder dialog returned no filesystem path.");
                selectedPath = path;
                return true;
            }
            finally
            {
                if (name != IntPtr.Zero) Marshal.FreeCoTaskMem(name);
                if (result != null) Marshal.ReleaseComObject(result);
                if (initial != null) Marshal.ReleaseComObject(initial);
                if (instance != null && Marshal.IsComObject(instance)) Marshal.ReleaseComObject(instance);
            }
        }
    }
}
