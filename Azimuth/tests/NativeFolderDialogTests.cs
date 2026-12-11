using System;
using System.IO;
using System.Windows.Forms;

namespace Azimuth
{
    internal static class NativeFolderDialogTests
    {
        [STAThread]
        private static int Main(string[] args)
        {
            string directory = Path.Combine(Path.GetTempPath(), "AzimuthFolderTests-" + Guid.NewGuid());
            Directory.CreateDirectory(directory);
            try
            {
                Check(NativeFolderDialog.ResolveInitialFolder(null) == "", "null path");
                Check(NativeFolderDialog.ResolveInitialFolder("") == "", "empty path");
                Check(NativeFolderDialog.ResolveInitialFolder(Path.Combine(directory, "missing")) == "", "missing path");
                Check(NativeFolderDialog.ResolveInitialFolder(directory + Path.DirectorySeparatorChar) == directory, "trailing separator");
                string root = Path.GetPathRoot(directory);
                Check(NativeFolderDialog.ResolveInitialFolder(root) == root, "drive root");
                string nested = Path.Combine(directory, "Music folder");
                Directory.CreateDirectory(nested);
                Check(NativeFolderDialog.ResolveInitialFolder(nested) == nested, "existing nested folder");
                Check(NativeFolderDialog.IsCancellation(unchecked((int)0x800704C7)), "cancel HRESULT");
                Check(!NativeFolderDialog.IsCancellation(unchecked((int)0x80004005)), "failure is not cancellation");
                Check(!NativeFolderDialog.IsCancellation(0), "success is not cancellation");
                Console.WriteLine("Native folder dialog helper tests passed.");

                if (args.Length > 0 && (args[0] == "--interactive" || args[0] == "--legacy"))
                {
                    Application.EnableVisualStyles();
                    using (var owner = new Form())
                    using (var legacy = new FolderBrowserDialog())
                    {
                        owner.Text = "Azimuth folder dialog smoke test";
                        owner.Show();
                        Console.WriteLine("Expected initial folder: " + nested);
                        string selected;
                        bool accepted = args[0] == "--legacy"
                            ? NativeFolderDialog.TrySelectLegacy(owner, legacy, nested, out selected)
                            : NativeFolderDialog.TrySelect(owner, legacy, nested, out selected);
                        Console.WriteLine(accepted ? "Selected: " + selected : "Cancelled");
                    }
                }
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return 1;
            }
            finally { Directory.Delete(directory, true); }
        }

        private static void Check(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException("Failed: " + name);
        }
    }
}
