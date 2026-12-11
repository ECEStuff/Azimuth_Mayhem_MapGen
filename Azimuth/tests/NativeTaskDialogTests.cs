using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Azimuth
{
    internal static class NativeTaskDialogTests
    {
        private static void Check(bool condition, string description)
        {
            if (!condition) throw new InvalidOperationException(description);
        }

        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                TestLayout();
                TestOptions();
                TestStructuredLayout();
                TestResultsAndFallback();
                Console.WriteLine("PASS: Native TaskDialog structure, options, results and fallback routing.");
                if (Array.IndexOf(args, "--ui") >= 0) TestNativeUi();
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("FAIL: " + ex);
                return 1;
            }
        }

        private static void TestLayout()
        {
            Type t = typeof(NativeTaskDialogConfig);
            Check(Marshal.SizeOf(t) == (IntPtr.Size == 4 ? 96 : 160), "TASKDIALOGCONFIG size");
            Check(Marshal.OffsetOf(t, "Parent").ToInt32() == 4, "Parent offset (packed)");
            Check(Marshal.OffsetOf(t, "DefaultButton").ToInt32() == (IntPtr.Size == 4 ? 44 : 72), "DefaultButton offset");
            Check(Marshal.OffsetOf(t, "Width").ToInt32() == Marshal.SizeOf(t) - 4, "Width offset");
        }

        private static void TestOptions()
        {
            var parent = new IntPtr(42);
            var question = new IntPtr(123);
            NativeTaskDialogConfig c;
            Check(NativeTaskDialog.TryBuildConfig(parent, "Текст\r\nC:\\X3", "Заголовок",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2, question, out c), "Question config");
            Check(c.CommonButtons == 6 && c.DefaultButton == 7 && c.Flags == 0x1002, "No default, owner-relative, no cancellation");
            Check(c.MainIcon == question && c.Parent == parent, "Question icon and parent");
            Check(c.WindowTitle == "Заголовок" && c.Content == "Текст\r\nC:\\X3", "Preserved Unicode and multiline text");
            Check(c.Size == Marshal.SizeOf(typeof(NativeTaskDialogConfig)), "Structure size set");
            Check(c.ButtonCount == 0 && c.RadioButtonCount == 0 && c.Callback == IntPtr.Zero, "No custom controls or callback");
            foreach (var icon in new[] { MessageBoxIcon.Warning, MessageBoxIcon.Error, MessageBoxIcon.Information, MessageBoxIcon.None })
            {
                Check(NativeTaskDialog.TryBuildConfig(parent, "Text", "Title", MessageBoxButtons.OK,
                    icon, MessageBoxDefaultButton.Button1, IntPtr.Zero, out c), "OK config: " + icon);
                Check(c.CommonButtons == 1 && c.DefaultButton == 1 && c.Flags == 0x1008, "OK flags");
                int expected = icon == MessageBoxIcon.Warning ? 65535 : icon == MessageBoxIcon.Error ? 65534 : icon == MessageBoxIcon.Information ? 65533 : 0;
                Check(c.MainIcon == new IntPtr(expected), "Icon mapping: " + icon);
            }
            Check(NativeTaskDialog.TryBuildConfig(parent, "", "", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button1, IntPtr.Zero, out c) && c.DefaultButton == 6, "Yes default when explicitly requested");
            Check(!NativeTaskDialog.TryBuildConfig(parent, "", "", MessageBoxButtons.OKCancel, MessageBoxIcon.None,
                MessageBoxDefaultButton.Button1, IntPtr.Zero, out c), "Unsupported buttons fall back");
            Check(!NativeTaskDialog.TryBuildConfig(parent, "", "", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2, IntPtr.Zero, out c), "Unavailable question icon falls back");
            Check(!NativeTaskDialog.TryBuildConfig(parent, "", "", MessageBoxButtons.YesNo, MessageBoxIcon.None,
                MessageBoxDefaultButton.Button3, IntPtr.Zero, out c), "Unsupported default falls back");
        }

        private static void TestStructuredLayout()
        {
            NativeTaskDialogConfig c;
            const string heading = "Использовать эталон?";
            const string content = "Reference file:\r\nC:\\Games\\X3\\ConfigDefaults\\9972-L044.xml\r\n\r\nConfirm the edition and version.";
            Check(NativeTaskDialog.TryBuildConfig(new IntPtr(42), content, "Configuration editor",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2,
                IntPtr.Zero, out c, heading, 300), "Structured confirmation config");
            Check(c.MainInstruction == heading && c.Content == content && c.Width == 300, "Explicit heading and dialog-unit width");
            Check(c.WindowTitle == "Configuration editor" && c.DefaultButton == 7 && c.CommonButtons == 6,
                "Short title and safe default preserved");
            Check(c.Flags == 0x1000, "Structured dialog preserves cancellation and owner behavior");
            Check(NativeTaskDialog.TryBuildConfig(new IntPtr(42), "Ordinary text", "Title",
                MessageBoxButtons.OK, MessageBoxIcon.None, MessageBoxDefaultButton.Button1, IntPtr.Zero, out c), "Ordinary config");
            Check(c.MainInstruction == null && c.Width == 0 && c.Content == "Ordinary text", "Ordinary dialogs retain native sizing");
            Check(NativeTaskDialog.BuildFallbackText(heading, content) == heading + "\r\n\r\n" + content,
                "Fallback retains heading and full content");
            Check(NativeTaskDialog.BuildFallbackText(null, content) == content, "Unstructured fallback unchanged");
            Check(NativeTaskDialog.BuildFallbackText(heading, null) == heading, "Heading-only fallback");
        }

        private static void TestResultsAndFallback()
        {
            Check(NativeTaskDialog.MapResult(MessageBoxButtons.YesNo, 6) == DialogResult.Yes, "Yes result");
            Check(NativeTaskDialog.MapResult(MessageBoxButtons.YesNo, 7) == DialogResult.No, "No result");
            Check(NativeTaskDialog.MapResult(MessageBoxButtons.YesNo, 2) == DialogResult.Cancel, "Cancel never authorizes");
            Check(NativeTaskDialog.MapResult(MessageBoxButtons.YesNo, 1) == DialogResult.Cancel, "Unexpected OK never authorizes");
            Check(NativeTaskDialog.MapResult(MessageBoxButtons.YesNo, 999) == DialogResult.Cancel, "Unknown result never authorizes");
            Check(NativeTaskDialog.MapResult(MessageBoxButtons.OK, 1) == DialogResult.OK, "OK result");
            Check(NativeTaskDialog.MapResult(MessageBoxButtons.OK, 2) == DialogResult.OK, "OK dismissal");
            int calls = 0;
            Func<DialogResult> fallback = () => { calls++; return DialogResult.No; };
            foreach (var result in new[] { DialogResult.Yes, DialogResult.No, DialogResult.Cancel, DialogResult.OK })
                Check(NativeTaskDialog.Resolve(() => result, fallback) == result && calls == 0, "No repeat dialog after completion");
            Check(NativeTaskDialog.Resolve(() => null, fallback) == DialogResult.No && calls == 1, "Fallback once when unavailable");
        }

        // Explicitly opt in to interactive smoke testing; no real files are modified.
        private static void TestNativeUi()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var owner = new Form { Text = "Azimuth TaskDialog test", Width = 500, Height = 200 })
            {
                owner.Show();
                var result = NativeTaskDialog.TryShowNative(owner,
                    "Press Enter without changing the selected button. Expected result: No.\r\nПроверка текста.",
                    "Native confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
                Check(result == DialogResult.No, "Native warning failed or No was not selected");
                result = NativeTaskDialog.TryShowNative(owner, "Select Yes to verify the explicit affirmative result.",
                    "Native question", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
                Check(result == DialogResult.Yes, "Native question failed or Yes was not selected");
                result = NativeTaskDialog.TryShowNative(owner, "Dismiss with Escape or OK.", "Native error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error, MessageBoxDefaultButton.Button1);
                Check(result == DialogResult.OK, "Native error failed or OK result was not returned");
                result = NativeTaskDialog.TryShowNative(owner,
                    "Reference file:\r\nC:\\Games\\NoSteamX3\\Mayhem 3 ZH-R\\Azimuth\\ConfigDefaults\\9972-L044.xml\r\n\r\nPress Enter for No. Verify that the heading, path and content are readable.",
                    "Configuration editor", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2, "Use and remember this reference?", 300);
                Check(result == DialogResult.No, "Structured confirmation failed or No was not selected");
                result = NativeTaskDialog.TryShowNative(owner,
                    "Reference file:\r\nC:\\Games\\Mayhem 3 ZH-R\\Azimuth\\ConfigDefaults\\9972-L044.xml\r\n\r\nPress Enter for No. Check the title, path and heading at your current DPI.",
                    "Configuration editor", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2, "Use and remember this reference?", 300);
                Check(result == DialogResult.No, "Structured native confirmation failed or No was not selected");
                var fallback = NativeTaskDialog.Resolve(() => null, () => MessageBox.Show(owner,
                    "This is the intentionally forced fallback. Press Enter for No.", "Legacy fallback",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2));
                Check(fallback == DialogResult.No, "Legacy fallback result");
                owner.Close();
            }
            Console.WriteLine("PASS: Interactive native and forced legacy dialogs.");
        }
    }
}
