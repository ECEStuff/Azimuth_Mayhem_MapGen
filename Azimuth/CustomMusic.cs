// Validates custom tracks against reserved soundtrack IDs and existing files before importing them into X3.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Security.Cryptography;

namespace Azimuth
{
    public partial class CustomMusic : Form
    {
        public string SelectedFolder;
        private string m_x3root;

        public CustomMusic()
        {
            InitializeComponent();
            ThemeManager.Attach(this);
            X3Utils.SetControlChildrenText(this);
            Text = X3Utils.Ui("CustomMusic.Title");
            btnOk.DialogResult = DialogResult.None;
            lblFolderName.Text = string.Empty; // A folder path is data, not a localized caption.
            LoadHelpText();
        }

        public CustomMusic(string existingFolder, string x3root)
        {
            InitializeComponent();
            ThemeManager.Attach(this);
            X3Utils.SetControlChildrenText(this);
            Text = X3Utils.Ui("CustomMusic.Title");
            btnOk.DialogResult = DialogResult.None;
            lblFolderName.Text = existingFolder ?? string.Empty;
            m_x3root = x3root;
            LoadHelpText();
        }


        private void LoadHelpText()
        {
            // Help follows the UI language, not the installed game's language.
            string english = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                "HelpCustomMusic.txt");
            foreach (string path in new[] { X3Utils.HelpFile("HelpCustomMusic"), english }.Distinct())
            {
                try
                {
                    string help = File.ReadAllText(path, Encoding.UTF8);
                    if (string.IsNullOrWhiteSpace(help)) continue;
                    richTextBox1.Text = help;
                    return;
                }
                catch (IOException) { } // Missing or unreadable: try English.
                catch (UnauthorizedAccessException) { }
            }

            // The same English text file is embedded as a last-resort fallback.
            using (var stream = typeof(CustomMusic).Assembly.GetManifestResourceStream(
                "Azimuth.HelpCustomMusic.txt"))
            using (var reader = new StreamReader(stream, Encoding.UTF8))
                richTextBox1.Text = reader.ReadToEnd();
        }

        private void btnSelectFolder_Click(object sender, EventArgs e)
        {
            if (NativeFolderDialog.TrySelect(this, folderBrowserDialog1, lblFolderName.Text, out string selectedPath))
            {
                if (Directory.Exists(selectedPath))
                {
                    lblFolderName.Text = selectedPath;
                }
                else
                {
                    lblFolderName.Text = string.Empty;
                }
            }
        }

        private void btnOk_Click(object sender, EventArgs e)
        {
            string folder = lblFolderName.Text;

            if (!Directory.Exists(folder))
            {
                NativeTaskDialog.Show(this, X3Utils.Ui("CustomMusic.CustomMusicFolderDoesNotExist"), X3Utils.Ui("CustomMusic.CustomMusic"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                string[] sources = Directory.GetFiles(folder, "*.mp3");

                if (sources.Length < 10)
                {
                    NativeTaskDialog.Show(this, X3Utils.Ui("CustomMusic.YouNeedAtLeastMPFilesIn"), X3Utils.Ui("CustomMusic.CustomMusic"),
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string destinationFolder = Path.Combine(m_x3root, "soundtrack");
                Directory.CreateDirectory(destinationFolder);

                // Index existing MP3s by numeric ID, not literal filename.
                Dictionary<int, List<string>> existingById =
                    new Dictionary<int, List<string>>();

                foreach (string existing in Directory.GetFiles(destinationFolder, "*.mp3"))
                {
                    if (!int.TryParse(
                        Path.GetFileNameWithoutExtension(existing), out int id))
                        continue;

                    if (!existingById.TryGetValue(id, out List<string> matches))
                    {
                        matches = new List<string>();
                        existingById.Add(id, matches);
                    }

                    matches.Add(existing);
                }

                // Validate everything before copying.
                Dictionary<int, string> sourceById = new Dictionary<int, string>();
                List<KeyValuePair<string, string>> filesToCopy =
                    new List<KeyValuePair<string, string>>();

                foreach (string source in sources)
                {
                    string originalName = Path.GetFileName(source);
                    string numericName = X3Utils.Transmute(
                        Path.GetFileNameWithoutExtension(source));

                    if (!X3Utils.IsSectorMusicTrack(numericName))
                    {
                        throw new InvalidOperationException(
                            X3Utils.Ui("CustomMusic.MapsToReservedOrInvalidSoundtrackID.Message", originalName, numericName));
                    }

                    int trackId = int.Parse(numericName);

                    // Detect collisions within the selected custom folder.
                    if (sourceById.TryGetValue(trackId, out string previous))
                    {
                        throw new InvalidOperationException(
                            X3Utils.Ui("CustomMusic.AndBoth.Message", Path.GetFileName(previous), originalName, trackId));
                    }

                    sourceById.Add(trackId, source);
                    string destination = Path.Combine(destinationFolder, numericName + ".mp3");

                    // Detect collisions with existing game music.
                    if (existingById.TryGetValue(trackId, out List<string> matches))
                    {
                        // Reusing the exact same previously imported file is safe.
                        // Numeric aliases or different contents are not.
                        if (matches.Count != 1 || !string.Equals(matches[0], destination, StringComparison.OrdinalIgnoreCase) || !FilesAreIdentical(source, matches[0]))
                        {
                            throw new InvalidOperationException(
                                X3Utils.Ui("CustomMusic.ConflictsWithAnExistingMP.Message", originalName, trackId));
                        }

                        continue;
                    }

                    filesToCopy.Add(
                        new KeyValuePair<string, string>(source, destination));
                }

                if (sourceById.Count < 10)
                {
                    NativeTaskDialog.Show(this, X3Utils.Ui("CustomMusic.CustomMusicRequiresAtLeastUniqueUsable"), X3Utils.Ui("CustomMusic.CustomMusic"),
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Do not overwrite existing files.
                foreach (var file in filesToCopy)
                    File.Copy(file.Key, file.Value, false);

                SelectedFolder = folder;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                NativeTaskDialog.Show(this, X3Utils.Ui("CustomMusic.CustomMusicImportRejected.Message", ex.Message), X3Utils.Ui("CustomMusic.CustomMusic"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning, mainInstruction: X3Utils.Ui("Dialog.MusicImportFailed"), width: 320);
            }
        }

        private static bool FilesAreIdentical(string first, string second)
        {
            if (new FileInfo(first).Length != new FileInfo(second).Length)
                return false;

            using (var hash = SHA256.Create())
            using (var firstStream = File.OpenRead(first))
            using (var secondStream = File.OpenRead(second))
            {
                byte[] firstHash = hash.ComputeHash(firstStream);
                byte[] secondHash = hash.ComputeHash(secondStream);

                return firstHash.SequenceEqual(secondHash);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
