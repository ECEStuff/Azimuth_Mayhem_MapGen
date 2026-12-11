// Owns galaxy import, export, activation and save-slot ownership. Loading a map and installing it are separate operations.

using Newtonsoft.Json;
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
using System.Xml;
using System.Xml.Linq;
using System.Security;
using System.Text.RegularExpressions;

namespace Azimuth
{
    public partial class Persist : Form
    {
        private List<string> m_SavedGalaxyFolderNames = new List<string>();
        private string m_X3SaveFolder;
        private string m_CurX3RootFolder;
        private const string ActiveString = " (active)";
        public bool GalaxyWasLoaded = false;

        public event SettingsUpdated OnSettingsUpdated;

        public Persist()
        {
            InitializeComponent();
            ThemeManager.Attach(this);
            FormattedToolTip.Configure(tipSaveLoad);
        }
        public void Initialize()
        {
            m_X3SaveFolder = X3Utils.GetSetting("X3Save"); 
            m_CurX3RootFolder = X3Utils.GetSetting("X3Root"); 

            // Determine list of saved galaxies
            LoadSavedGalaxiesList();

            if (X3Galaxy.Instance.Sectors.Count == 0)
            {
                btnSaveNew.Enabled = false;
            }

            SetupLocalization();
        }

        private void SetupLocalization()
        {
            this.Text = X3Utils.GetLocalizedText("{SaveLoadFormTitle}");
            X3Utils.SetControlChildrenText(this);

            foreach (var button in new[] {btnSaveNew, btnRandomName, btnLoadSelected, btnSetGalaxyAsCurrent, btnIdentifyCurrentSaves, btnDeleteGalaxy})
            {
                string tip = X3Utils.GetLocalizedText("{Tips." + button.Name + "}");
                if (!string.IsNullOrWhiteSpace(tip))
                    tipSaveLoad.SetToolTip(button, tip);
            }
        }

        private void Message(string msg, bool clear = false)
        {
            if (clear)
                rtb1.Clear();
            rtb1.AppendText(msg + "\r\n");
        }

        /// <summary>
        /// Loads up 'most' of the data associated with a map.  If the map was created by the older original generator, we will not know the settings used to create that map so 
        /// none of that is loaded.  Also, the Gamestarts.xml is not loaded, so any start location that was set in there is lost.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnLoadSelected_Click(object sender, EventArgs e)
        {
            if (lbAvailableGalaxies.SelectedItem == null) return;       // nothing selected to load.

            string mapToLoad = SelectedGalaxyName;

            Message(X3Utils.Ui("Persist.MapIsLoadingIntoTheGeneratorFor", mapToLoad), true);
            Message(X3Utils.Ui("Persist.HereAreSomeSystemStatisticsForThe"));

            var loaded = new X3Galaxy(0, 0);
            try
            {
                string folder = Path.Combine(m_CurX3RootFolder, "mayhem_galaxies", mapToLoad);
                string language = X3Utils.GetLocalizedText("language_id_file");
                loaded.LoadFrom_X3_Universe_XML(Path.Combine(folder, @"addon\maps\x3_universe.xml"));
                loaded.LoadFrom_X3_Universe_Settings(Path.Combine(folder, "GalaxySettings.json"));
                loaded.Load9970_XML(Path.Combine(folder, $@"addon\t\9970-L0{language}.xml"));
                loaded.Load00044_XML(Path.Combine(folder, $@"addon\mov\000{language}.xml"));
                var settings = loaded.GalaxyCreationSettings;
                if (settings.GridWidth != 0 || settings.GridHeight != 0)
                {
                    if (settings.GridWidth < loaded.MaxX || settings.GridHeight < loaded.MaxY ||
                        settings.GridWidth > 99 || settings.GridHeight > 99)
                        throw new InvalidDataException(X3Utils.Ui("Persist.InvalidSavedGalaxyDimensions"));
                    loaded.SetSize(settings.GridWidth, settings.GridHeight);
                }
                else if (File.Exists(Path.Combine(folder, "GalaxySettings.json")) &&
                    settings.GalaxySize >= 0 && settings.GalaxySize <= 2 &&
                    (settings.MapType == 0 || settings.MapType == 1))
                {
                    // Legacy Azimuth maps recorded the preset, but not empty outer rows and columns.
                    var preset = settings.PresetGridSize(legacy: true);
                    if (loaded.MaxX <= preset.Width && loaded.MaxY <= preset.Height)
                        loaded.SetSize(preset.Width, preset.Height);
                }
                if (!File.Exists(Path.Combine(folder, "GalaxySettings.json")))
                    settings.GalaxySize = loaded.Sectors.Count <= 85 ? 0 : loaded.Sectors.Count <= 144 ? 1 : 2;
                settings.GridWidth = loaded.MaxX;
                settings.GridHeight = loaded.MaxY;
                int[] spread = { settings.ArgonSpread, settings.BoronSpread, settings.SplitSpread,
                    settings.ParanidSpread, settings.TeladiSpread, settings.TerranSpread };
                if (spread.Any(value => value < -50 || value > 50) || settings.FogLevelPercent < 0 ||
                    settings.FogLevelPercent > 100 || settings.Relations == null ||
                    settings.Relations.GetLength(0) != 6 || settings.Relations.GetLength(1) != 6)
                    throw new InvalidDataException(X3Utils.Ui("Persist.GalaxySettingsContainUnsupportedValues"));
            }
            catch (Exception ex)
            {
                Message(X3Utils.Ui("Persist.CouldNotLoadGalaxy.Message", ex.Message));
                return;
            }
            if (!Form1.ConfirmDiscard(this, X3Utils.Ui("Persist.LoadAnotherGalaxy")))
                return;
            var current = X3Galaxy.Instance;
            current.SetSize(loaded.MaxX, loaded.MaxY);
            current.Sectors = loaded.Sectors;
            current.GalaxyCreationSettings = loaded.GalaxyCreationSettings;
            current.HasUnsavedChanges = false;
            current.HasUnsavedManualEdits = false;
            GalaxyWasLoaded = true;
            btnSaveNew.Enabled = true;
            OnSettingsUpdated?.Invoke();

            // Double Check was ok.  Are there any systems we loaded from the Map file that were not assigned a StreamID from the 00044 file..
            // var val = X3Galaxy.Instance.Sectors.FindAll(item => item.StreamID == 0);


            // Here, we can run some stats on the loaded galaxy.
            //<t id="10000101">5</t>            // Dejure Owner:        id = 1000 + SectorLocation      20% chance galaxy wide for an actual owner. some races up to 5%, while others at 1%.  odd.
            //<t id="10010101">0</t>            // smugglers:           id = 1001 + SectorLocation      Not used
            //<t id="10020101">48</t>           // Xenons:              id = 1002 + SectorLocation      Abnormal signals.  0-60, average 23.    30% of these are at 0.
            //<t id="10030101">0</t>            // Terrans:             id = 1003 + "                   20% chance galaxy wide.
            //<t id="10040101">99</t>           // research:            id = 1004 + "                   40-100, average 70
            //<t id="10050101">9</t>            // support              id = 1005 + "                   Number of stations supported in system.  Normal target average 9.65; modifier totals scale by 0.8 (Saboteur) or 1.2 (Extra), rounded to whole stations.
            //<t id="10060101">107</t>          // manpower             id = 1006 + "                   Population of system (60-130, average 95)
            //<t id="10070101">-1</t>           // cluster              id = 1007 + "                   Not Used.  Set to -1 to duplicate old program.
            //<t id="10080101">3 </t >          // production           id = 1008 + "                   Type of Food produced.  See EFood above for enumeration.
            //<t id="10090101">1</t>            // consumption          id = 1009 + "                   Type of food consumed.  See EFood.
            //<t id="10100101">4</t>            // company              id = 1010 + "                   17-21% chance galaxy wide for a company to exist in system.  1-5% per race + 1 company in unknown space.
            //                                                                                          Change this to be more evenly distributed.
            int secct = X3Galaxy.Instance.Sectors.Count();
            int gatect = X3Galaxy.Instance.Sectors.Sum(sector => sector.Gates.Count);
            string mapdimensions = $"{X3Galaxy.Instance.MaxX}, {X3Galaxy.Instance.MaxY}";
            int dejurect = X3Galaxy.Instance.Sectors.Count(item => item.SectorCreationData.DejureOwner != 0);
            int numdejurenotinsameracespace = X3Galaxy.Instance.Sectors.Count(item => item.SectorCreationData.DejureOwner != item.r && item.SectorCreationData.DejureOwner != 0);
            int argondejurecount = X3Galaxy.Instance.Sectors.Count(item => item.SectorCreationData.DejureOwner == 1);
            int borondejurecount = X3Galaxy.Instance.Sectors.Count(item => item.SectorCreationData.DejureOwner == 2);
            int splitdejurecount = X3Galaxy.Instance.Sectors.Count(item => item.SectorCreationData.DejureOwner == 3);
            int paraniddejurecount = X3Galaxy.Instance.Sectors.Count(item => item.SectorCreationData.DejureOwner == 4);
            int teladidejurecount = X3Galaxy.Instance.Sectors.Count(item => item.SectorCreationData.DejureOwner == 5);
            int terrandejurecount = X3Galaxy.Instance.Sectors.Count(item => item.SectorCreationData.DejureOwner == (int)ERace.Terran);
            int terrancount = X3Galaxy.Instance.Sectors.Count(item => item.SectorCreationData.Terrans == 1);
            int nocompaniescount = X3Galaxy.Instance.Sectors.Count(item => item.SectorCreationData.Company == -1);

            int company = (int)ECompany.Markus;
            int race = (int)X3Utils.GetRaceForCompany((ECompany)company);
            int companycount = X3Galaxy.Instance.Sectors.Count(item => item.SectorCreationData.Company == company);
            int companyinNonRaceSpace = X3Galaxy.Instance.Sectors.Count(item => item.SectorCreationData.Company == company && item.r != race);
            int? kk = X3Galaxy.Instance.Sectors.Find(item => item.SectorCreationData.Company == company && item.r != race)?.r;

            int avgSectorSize = (int)X3Galaxy.Instance.Sectors.Average(item => item.size);
            // Find average, minimum, and max offset of North gate from system X center?
            int avgGateOffset = (int)X3Galaxy.Instance.Sectors.SelectMany(sector => sector.Gates).Where(gate => gate.gid == (int)EGateDirection.South).Select(gate => gate.x).DefaultIfEmpty().Average();
            int minGateOffset = (int)X3Galaxy.Instance.Sectors.SelectMany(sector => sector.Gates).Where(gate => gate.gid == (int)EGateDirection.South).Select(gate => gate.x).DefaultIfEmpty().Min();
            int maxGateOffset = (int)X3Galaxy.Instance.Sectors.SelectMany(sector => sector.Gates).Where(gate => gate.gid == (int)EGateDirection.South).Select(gate => gate.x).DefaultIfEmpty().Max();
            // Find average distance (gate.z) of North gate in comparison to the system size (size)
            int avgGateDist = (int)X3Galaxy.Instance.Sectors.SelectMany(sector => sector.Gates).Where(gate => gate.gid == (int)EGateDirection.South).Select(gate => gate.z).DefaultIfEmpty().Average();
            int minGateDist = (int)X3Galaxy.Instance.Sectors.SelectMany(sector => sector.Gates).Where(gate => gate.gid == (int)EGateDirection.South).Select(gate => gate.z).DefaultIfEmpty().Min();
            int maxGateDist = (int)X3Galaxy.Instance.Sectors.SelectMany(sector => sector.Gates).Where(gate => gate.gid == (int)EGateDirection.South).Select(gate => gate.z).DefaultIfEmpty().Max();
            // Find offset above/below ecliptic plane.
            int minGateDepth = (int)X3Galaxy.Instance.Sectors.SelectMany(sector => sector.Gates).Where(gate => gate.gid == (int)EGateDirection.South).Select(gate => gate.y).DefaultIfEmpty().Min();
            int maxGateDepth = (int)X3Galaxy.Instance.Sectors.SelectMany(sector => sector.Gates).Where(gate => gate.gid == (int)EGateDirection.South).Select(gate => gate.y).DefaultIfEmpty().Max();


            // some random stats for fun.
            Message(X3Utils.Ui("Persist.SectorCount"), secct);
            Message(X3Utils.Ui("Persist.GateCount"), gatect);
            Message(X3Utils.Ui("Persist.GalaxyDimensions.Message", mapdimensions));

            Message(X3Utils.Ui("Persist.AverageSectorSize"), avgSectorSize);
            Message(X3Utils.Ui("Persist.AverageGateOffset"), avgGateOffset);
            Message(X3Utils.Ui("Persist.MinGateOffset"), minGateOffset);            // +/- 17% of system size.
            Message(X3Utils.Ui("Persist.MaxGateOffset"), maxGateOffset);
            Message(X3Utils.Ui("Persist.AverageGateDistance"), avgGateDist);
            Message(X3Utils.Ui("Persist.MinGateDistance"), minGateDist);            // 55-125% of system size.
            Message(X3Utils.Ui("Persist.MaxGateDistance"), maxGateDist);
            Message(X3Utils.Ui("Persist.MinGateDepth.Message", minGateDepth));
            Message(X3Utils.Ui("Persist.MaxGateDepth.Message", maxGateDepth));


            Message(X3Utils.Ui("Persist.DejureCount", dejurect * 100/secct), dejurect);
            Message(X3Utils.Ui("Persist.DejureRaceFoundInNonDejureOwned"), numdejurenotinsameracespace);
            Message(X3Utils.Ui("Persist.ArgonDejureOwnerCount", argondejurecount * 100/secct), argondejurecount);
            Message(X3Utils.Ui("Persist.BoronDejureOwnerCount", borondejurecount * 100 / secct), borondejurecount);
            Message(X3Utils.Ui("Persist.SplitDejureOwnerCount", splitdejurecount * 100 / secct), splitdejurecount);
            Message(X3Utils.Ui("Persist.ParanidDejureOwnerCount", paraniddejurecount * 100 / secct), paraniddejurecount);
            Message(X3Utils.Ui("Persist.TeladiDejureOwnerCount", teladidejurecount * 100 / secct), teladidejurecount);
            Message(X3Utils.Ui("Persist.TerranDejureOwnerCount", terrandejurecount * 100 / secct), terrandejurecount);
            Message(X3Utils.Ui("Persist.AbnormalSignalsMin"), X3Galaxy.Instance.Sectors.Min(item => item.SectorCreationData.Xenons));
            Message(X3Utils.Ui("Persist.AbnormalSignalsAt"), X3Galaxy.Instance.Sectors.Count(item => item.SectorCreationData.Xenons == 0));
            Message(X3Utils.Ui("Persist.AbnormalSignalsMax"), X3Galaxy.Instance.Sectors.Max(item => item.SectorCreationData.Xenons));
            Message(X3Utils.Ui("Persist.AbnormalSignalsAvg"), (int)X3Galaxy.Instance.Sectors.Average(item => item.SectorCreationData.Xenons));
            Message(X3Utils.Ui("Persist.AbnormalSignalsAvgInXenonSpace"), (int)X3Galaxy.Instance.Sectors.Where(item => item.r == 6).Select(item => item.SectorCreationData.Xenons).DefaultIfEmpty().Average());
            Message(X3Utils.Ui("Persist.TerranMemoryCount", terrancount * 100 / secct), terrancount);
            // Use the loaded galaxy's modifier, not the options for a future generation.
            var statSettings = X3Galaxy.Instance.GalaxyCreationSettings;
            var sectors = X3Galaxy.Instance.Sectors;
            Message(X3Utils.Ui("Persist.ResearchMin"), sectors.Min(item => item.SectorCreationData.Research));
            Message(X3Utils.Ui("Persist.ResearchMax"), sectors.Max(item => item.SectorCreationData.Research));
            Message(X3Utils.Ui("Persist.ResearchAvg") + ":  " + sectors.Average(item => item.SectorCreationData.Research).ToString("0.00"));
            Message(X3Utils.Ui("Persist.ResearchHigh", statSettings.HighResearchThreshold),
                sectors.Count(item => item.SectorCreationData.Research >= statSettings.HighResearchThreshold));
            Message(X3Utils.Ui("Persist.SupportMin"), sectors.Min(item => item.SectorCreationData.Support));
            Message(X3Utils.Ui("Persist.SupportMax"), sectors.Max(item => item.SectorCreationData.Support));
            Message(X3Utils.Ui("Persist.SupportAvg") + ":  " + sectors.Average(item => item.SectorCreationData.Support).ToString("0.00"));
            Message(X3Utils.Ui("Persist.SupportHigh", statSettings.HighSupportThreshold),
                sectors.Count(item => item.SectorCreationData.Support >= statSettings.HighSupportThreshold));
            Message(X3Utils.Ui("Persist.PopulationMin"), sectors.Min(item => item.SectorCreationData.Manpower));
            Message(X3Utils.Ui("Persist.PopulationMax"), sectors.Max(item => item.SectorCreationData.Manpower));
            Message(X3Utils.Ui("Persist.PopulationAvg") + ":  " + sectors.Average(item => item.SectorCreationData.Manpower).ToString("0.00"));
            Message(X3Utils.Ui("Persist.PopulationHigh", statSettings.HighManpowerThreshold),
                sectors.Count(item => item.SectorCreationData.Manpower >= statSettings.HighManpowerThreshold));
            Message(X3Utils.Ui("Persist.CompanyCount", (ECompany)company), companycount);
            //Message($"{(ECompany)company} Companies not in their race Space (one found in {(ERace)kk})", companyinNonRaceSpace); 

        }

        private void Message(string msg, int val)
        {
            rtb1.AppendText(msg + $":  {val}\r\n");
        }

        private void LoadSavedGalaxiesList()
        {
            lbAvailableGalaxies.Items.Clear();
            m_SavedGalaxyFolderNames.Clear();

            // Check to see if the galaxies folder exists.
            if (File.Exists(m_CurX3RootFolder + "\\X3AP.exe"))
            {
                if (!Directory.Exists(m_CurX3RootFolder + "\\mayhem_galaxies"))
                {
                    Directory.CreateDirectory(m_CurX3RootFolder + "\\mayhem_galaxies");
                }
            }
            else
            {
                NativeTaskDialog.Show(this, X3Utils.Ui("Persist.WarningTheFolderYouSpecifiedForX", m_CurX3RootFolder), X3Utils.Ui("Dialog.InstallationFolder"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning, width: 320);
                return;
            }

            // Keep the active galaxy at the top; sort the remaining entries by name.
            // The backing names and the ListBox MUST be populated in the same order:
            // SelectedGalaxyName uses the selected index to identify the physical folder.
            string activeGalaxy = GetActiveMap();
            var folders = Directory.GetDirectories(Path.Combine(m_CurX3RootFolder, "mayhem_galaxies"))
                .Select(path => new DirectoryInfo(path).Name)
                .OrderBy(name => string.Equals(name, activeGalaxy, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                .ThenBy(name => name, StringComparer.CurrentCultureIgnoreCase);

            foreach (string folder in folders)
            {
                m_SavedGalaxyFolderNames.Add(folder);
                bool isActive = string.Equals(folder, activeGalaxy, StringComparison.OrdinalIgnoreCase);
                lbAvailableGalaxies.Items.Add(isActive ? folder + ActiveString : folder);
            }
        }

        private string OwnerFile => Path.Combine(m_X3SaveFolder, "Azimuth.LiveSaves.json");

        private static string NormalizeRoot(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path))
                throw new InvalidDataException(X3Utils.Ui("Persist.InvalidXInstallationPath"));

            string full = Path.GetFullPath(path);
            string root = Path.GetPathRoot(full);

            return full.Length == root.Length
                ? root
                : full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }

        private LiveSaveOwner ReadLiveOwner()
        {
            if (!File.Exists(OwnerFile))
                return null;

            var owner = JsonConvert.DeserializeObject<LiveSaveOwner>(
                File.ReadAllText(OwnerFile));

            if (owner == null || !ValidGalaxyName(owner.GalaxyName))
                throw new InvalidDataException(X3Utils.Ui("Persist.InvalidAzimuthLiveSaveOwnershipRecord"));

            owner.InstallRoot = NormalizeRoot(owner.InstallRoot);
            return owner;
        }

        private static bool SameOwner(LiveSaveOwner first, LiveSaveOwner second)
        {
            return first != null && second != null &&
                string.Equals(first.InstallRoot, second.InstallRoot,
                    StringComparison.OrdinalIgnoreCase) &&
                string.Equals(first.GalaxyName, second.GalaxyName,
                    StringComparison.OrdinalIgnoreCase);
        }

        private static void WriteLiveOwner(
            GalaxyFileTransaction tx, string destination, LiveSaveOwner owner)
        {
            string temp = Path.GetTempFileName();
            try
            {
                File.WriteAllText(temp,
                    JsonConvert.SerializeObject(owner, Newtonsoft.Json.Formatting.Indented));
                tx.Copy(temp, destination);
            }
            finally
            {
                File.Delete(temp);
            }
        }

        // This function is used to properly back up saves in case this tool is used from another Mayhem installation.
        private string SaveBackupFolder(LiveSaveOwner owner)
        {
            string key = owner.InstallRoot.ToUpperInvariant();
            byte[] bytes = Encoding.UTF8.GetBytes(key);

            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                string installId = BitConverter.ToString(sha.ComputeHash(bytes), 0, 8).Replace("-", "");
                return Path.Combine(m_X3SaveFolder, "Azimuth_Backups", installId, owner.GalaxyName);
            }
        }

        private LiveSaveOwner OwnerFor(string name)
        {
            return new LiveSaveOwner { InstallRoot = NormalizeRoot(m_CurX3RootFolder), GalaxyName = name };
        }

        private void IdentifyCurrentSaves(object sender, EventArgs e)
        {
            if (lbAvailableGalaxies.SelectedIndex < 0)
            {
                Message(X3Utils.Ui("Persist.SelectTheGalaxyThatOwnsTheCurrent"));
                return;
            }
            try
            {
                var owner = OwnerFor(SelectedGalaxyName);
                int slots = Directory.GetFiles(m_X3SaveFolder, "*.sav").Length;
                if (slots == 0)
                {
                    Message(X3Utils.Ui("Persist.ThereAreNoLiveSavesToIdentify"));
                    return;
                }

                var previous = ReadLiveOwner();
                string prior = previous == null ? X3Utils.Ui("Persist.Unknown") : previous.GalaxyName + X3Utils.Ui("Persist.In.Message", previous.InstallRoot);
                string question = X3Utils.Ui("Persist.SaveFolderRecordedOwner.Message", m_X3SaveFolder, prior, slots, owner.GalaxyName, owner.InstallRoot);
                if (NativeTaskDialog.Show(this, question, X3Utils.Ui("Dialog.SaveLoad"),
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2, mainInstruction: X3Utils.Ui("Dialog.IdentifySavesQuestion"), width: 340) != DialogResult.Yes)
                    return;

                GalaxyFileTransaction.Run(tx => WriteLiveOwner(tx, OwnerFile, owner));
                Message(X3Utils.Ui("Persist.RecordedAsTheOwnerOfTheCurrent", owner.GalaxyName));
            }
            catch (Exception ex)
            {
                NativeTaskDialog.Show(this, ex.Message, X3Utils.Ui("Persist.CouldNotIdentifyCurrentSaves"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error, width: 320);
            }
        }

        private string SelectedGalaxyName => m_SavedGalaxyFolderNames[lbAvailableGalaxies.SelectedIndex];

        private static bool ValidGalaxyName(string name)
        {
            return !string.IsNullOrWhiteSpace(name) && name == name.Trim() &&
                !name.EndsWith(".") && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 &&
                !Regex.IsMatch(name.Split('.')[0].TrimEnd(), @"^(CON|PRN|AUX|NUL|CONIN\$|CONOUT\$|(?:COM|LPT)[1-9¹²³])$",
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        private string GetActiveMap()
        {
            return X3Utils.GetSettingsMap(m_CurX3RootFolder + "GalaxySettings.json");
        }

        /// <summary>
        /// Saves the active Galaxy into a new folder.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnSaveNew_Click(object sender, EventArgs e)
        {


            string attributeError = new GalaxyEditRules(X3Galaxy.Instance).AttributeError();
            if (attributeError != null) { NativeTaskDialog.Show(this, X3Utils.Ui(attributeError), X3Utils.Ui("Persist.InvalidGalaxy"),
                MessageBoxButtons.OK, MessageBoxIcon.Warning, width: 260); return; }
            if (X3Galaxy.Instance.GalaxyCreationSettings.TerritorySeeds != null)
            {
                string reason = new GalaxyEditRules(X3Galaxy.Instance).CurrentError();
                if (reason != null) { NativeTaskDialog.Show(this, X3Utils.Ui(reason), X3Utils.Ui("Persist.InvalidGalaxy"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning, width: 260); return; }
            }

            // 1.77 - just double check that the map has at least one unknown enclave system.
            if (!X3Galaxy.HasUnknownEnclave())
            {
                NativeTaskDialog.Show(this, X3Utils.Ui("Persist.ThisGalaxyCannotBeSavedBecauseIt"), X3Utils.Ui("Persist.InvalidGalaxy"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning, width: 280);
                return;
            }

            // Azimuth 2.0 - Check for connectivity.
            GateNetworkReport network = X3Galaxy.Instance.AnalyzeGateNetwork();

            if (network.GatelessSectors > 0 || network.OutsideLargestNetwork > 0 || network.MissingDestinations > 0 || network.MissingReturnGates > 0)
            {
                NativeTaskDialog.Show(this, X3Utils.Ui("Persist.ThisGalaxyHasInvalidGateConnectionsPlease"), X3Utils.Ui("Persist.InvalidGalaxy"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning, width: 260);

                return;
            }

            if (tbGalaxyName.Text == string.Empty)
            {
                tbGalaxyName.Text = X3Utils.GetRandomString(3) + "-" + X3Utils.GetRandomNumber(2);
            }

            string name = tbGalaxyName.Text;
            if (!ValidGalaxyName(name))
            {
                NativeTaskDialog.Show(this, X3Utils.Ui("Persist.EnterAValidFolderNameForThis"), X3Utils.Ui("Dialog.SaveGalaxy"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool active;
            string root = Path.Combine(m_CurX3RootFolder, "mayhem_galaxies");
            string destination = Path.Combine(root, name);
            string staging = Path.Combine(m_CurX3RootFolder, ".azimuth-" + Guid.NewGuid().ToString("N"));
            var galaxy = X3Galaxy.Instance;
            string previousName = galaxy.GalaxyCreationSettings.GalaxyName;
            try
            {
                active = string.Equals(name, GetActiveMap(), StringComparison.OrdinalIgnoreCase);
                bool exists = Directory.Exists(destination);
                if (active || exists)
                {
                    string question = active ? X3Utils.GetLocalizedText("{UpdateActiveMapWarning}")
                        : X3Utils.Ui("Persist.OverwriteSavedGalaxy", name);
                    if (NativeTaskDialog.Show(this, string.Empty, X3Utils.Ui("Dialog.SaveGalaxy"),
                        MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2, mainInstruction: question, width: 280) != DialogResult.Yes)
                        return;
                }

                galaxy.GalaxyCreationSettings.GalaxyName = name;
                WriteGalaxyFiles(staging);
                string[] files = GalaxyFiles();
                ValidateGalaxyFiles(staging, files, name);
                if (exists)
                    GalaxyFileTransaction.Run(tx => CopyGalaxyFiles(tx, files, staging, destination));
                else
                    Directory.Move(staging, destination);
            }
            catch (Exception ex)
            {
                galaxy.GalaxyCreationSettings.GalaxyName = previousName;
                NativeTaskDialog.Show(this, X3Utils.Ui("Persist.CouldNotSaveGalaxy.Message", ex.Message), X3Utils.Ui("Dialog.SaveGalaxy"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error, width: 320);
                return;
            }
            finally
            {
                try { if (Directory.Exists(staging)) Directory.Delete(staging, true); }
                catch (IOException ex) { Message(ex.Message); }
                catch (UnauthorizedAccessException ex) { Message(ex.Message); }
            }

            galaxy.HasUnsavedChanges = false;
            galaxy.HasUnsavedManualEdits = false;
            LoadSavedGalaxiesList();
            Message(X3Utils.Ui("Persist.SavedGalaxy", name), true);
            if (active)
                Message(ActivateMap(name, switchLiveSaves: false) ? X3Utils.Ui("Persist.TheInstalledGalaxyWasUpdated") : X3Utils.Ui("Persist.SavedButActivationFailed"));
            else
                Message(X3Utils.Ui("Persist.ToPlayThisMapFirstSetIt"));
        }

        private string[] GalaxyFiles()
        {
            string language = X3Utils.GetLocalizedText("language_id_file");
            return new[] { @"addon\maps\x3_universe.xml", @"addon\director\start.xml", @"objects\cut\00749.bod",
                @"addon\maps\WareTemplate.xml", $@"addon\mov\000{language}.xml", $@"addon\t\8379-L0{language}.xml",
                $@"addon\t\9970-L0{language}.xml", @"addon\types\gamestarts.xml", @"addon\types\jobs.txt",
                @"addon\types\TBackgrounds.txt", "GalaxySettings.json" };
        }

        private static void ValidateGalaxyFiles(string folder, string[] files, string name)
        {
            foreach (string relative in files)
            {
                string path = Path.Combine(folder, relative);
                using (var stream = File.OpenRead(path))
                {
                    if (relative == @"addon\maps\WareTemplate.xml" || relative == @"addon\types\jobs.txt")
                        continue;
                    if (stream.Length == 0)
                        throw new InvalidDataException(X3Utils.Ui("Persist.EmptyGalaxyFile.Message", path));
                    if (path.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                        new XmlDocument().Load(stream);
                }
            }
            if (!string.Equals(X3Utils.GetSettingsMap(Path.Combine(folder, "GalaxySettings.json")), name,
                StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException(X3Utils.Ui("Persist.TheGalaxyNameInGalaxySettingsJsonDiffers"));
        }

        private static void CopyGalaxyFiles(GalaxyFileTransaction tx, IEnumerable<string> files, string source, string destination)
        {
            foreach (string relative in files)
                tx.Copy(Path.Combine(source, relative), Path.Combine(destination, relative));
        }

        private void WriteGalaxyFiles(string destroot)
        {
            string src, dest;
            string language = X3Utils.GetLocalizedText("language_id_file");
            Directory.CreateDirectory(destroot);
            Directory.CreateDirectory(destroot + "\\addon");
            Directory.CreateDirectory(destroot + "\\addon\\director");
            Directory.CreateDirectory(destroot + "\\addon\\maps");
            Directory.CreateDirectory(destroot + "\\addon\\mov");
            Directory.CreateDirectory(destroot + "\\addon\\t");
            Directory.CreateDirectory(destroot + "\\addon\\types");
            Directory.CreateDirectory(destroot + "\\objects");
            Directory.CreateDirectory(destroot + "\\objects\\cut");

            // Create /addon/maps/x3_universe.xml
            X3Galaxy.Instance.CreateX3UniverseFile(destroot + "\\addon\\maps\\x3_universe.xml");

            // Create /addon/director/start.xml
            src = m_CurX3RootFolder + "mayhem_data\\template_start.xml";
            dest = destroot + "\\addon\\director\\start.xml";
            File.Copy(src, dest, true);

            // Create \objects\cut\00749.bod file
            dest = destroot + "\\objects\\cut\\00749.bod";
            string bod = BodGen.Generate_00749();
            File.WriteAllText(dest, bod);

            // Create /addon/maps/WareTemplate.xml.  Apparently this is blank.
            dest = destroot + "\\addon\\maps\\WareTemplate.xml";
            File.WriteAllText(dest, "");
            // Create /addon/mov/00044.xml
            src = m_CurX3RootFolder + "mayhem_data\\template_00044.xml";
            dest = destroot + $"\\addon\\mov\\000{language}.xml";
            Create00044(src, dest);

            // Create /addon/t/8379-L044.xml
            src = m_CurX3RootFolder + "mayhem_data\\template_8379-L044.xml";
            dest = destroot + $"\\addon\\t\\8379-L0{language}.xml";
            Create8379(src, dest);

            // Create /addon/t/9970-L044.xml
            dest = destroot + $"\\addon\\t\\9970-L0{language}.xml";
            Create9970(dest);

            // Create /addon/types/gamestarts.xml      (this is an override loaded automatically by X3)
            src = m_CurX3RootFolder +"mayhem_data\\template_gamestarts.xml";
            string src2 = m_CurX3RootFolder + "mayhem_data\\gamestart_ships.json";
            dest = destroot + "\\addon\\types\\gamestarts.xml";
            CreateGameStarts(src, src2, dest);

            // Create /addon/types/jobs.txt
            dest = destroot + "\\addon\\types\\jobs.txt";
            File.WriteAllText(dest, "");

            // Create /addon/types/TBackgrounds.txt         (this is an override loaded automatically by X3)
            src = m_CurX3RootFolder + "mayhem_data\\template_TBackgrounds.txt";
            dest = destroot + "\\addon\\types\\TBackgrounds.txt";
            CreateBackgrounds(src, dest);

            // Save current Galaxy settings to a json file.
            string settings = JsonConvert.SerializeObject(X3Galaxy.Instance.GalaxyCreationSettings, Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText(destroot + "\\GalaxySettings.json", settings);
        }

        private string Localize9970Template(string template)
        {
            StringBuilder sb = new StringBuilder(template);
            sb.Replace("{9970Dejure}", X3Utils.GetLocalizedText("{9970Dejure}"));
            sb.Replace("{9970Company}", X3Utils.GetLocalizedText("{9970Company}"));
            sb.Replace("{9970Abnormal}", X3Utils.GetLocalizedText("{9970Abnormal}"));
            sb.Replace("{9970Terran}", X3Utils.GetLocalizedText("{9970Terran}"));
            sb.Replace("{9970Population}", X3Utils.GetLocalizedText("{9970Population}"));

            sb.Replace("{9970Support}", X3Utils.GetLocalizedText("{9970Support}"));
            sb.Replace("{9970Research}", X3Utils.GetLocalizedText("{9970Research}"));
            sb.Replace("{9970Production}", X3Utils.GetLocalizedText("{9970Production}"));
            sb.Replace("{9970Consumption}", X3Utils.GetLocalizedText("{9970Consumption}"));

            return sb.ToString();
        }


        // Emit names (page 7), descriptions (page 19), and machine-readable parameters (page 9970).
        private void Create9970(string destination)
        {
            List<string> content = new List<string>();
            string secid = "";

            string language = X3Utils.GetLocalizedText("language_id");

            // Add header
            content.Add("<?xml version=\"1.0\" encoding=\"utf-8\" ?>");
            content.Add($"<language id=\"{language}\">");

            // Section 1 is list of systems
            content.Add("\t<page id=\"7\" title=\"Boardcomp.Sectornames\" descr=\"Names of all sectors(spoken by Boardcomputer)\" voice=\"yes\">");
            foreach (X3Sector sector in X3Galaxy.Instance.Sectors)
            {
                content.Add($"\t\t<t id=\"{sector.SectorID}\">{SecurityElement.Escape(sector.SectorName)}</t>");
            }
            content.Add("\t</page>");

            // Section 2 is list of sector data unique to Mayhem and their DISPLAYED strings for stats.  Terran Memory, Max Population for system etc..
            // Many of these are displayed using different colors depending on their value so they have to be specially formatted.
            string template = Localize9970Template(@"{sys_name} \(x:{sys_x}, y:{sys_y}\)\n\n{9970Dejure}: {sys_dejure}\n{9970Company}: {sys_corp}\n{9970Abnormal}: {sys_xenon} %\n{9970Terran}: {sys_terran}\n\n{9970Population}: {sys_population}\n{9970Support}: {sys_support}\n{9970Research}: {sys_research} %\n\n{9970Production}: {sys_production}\n{9970Consumption}: {sys_consumption}\n");

            content.Add("\t<page id=\"19\" title=\"Sector description\" descr=\"Long descriptions of all sectors\" voice=\"no\">");
            foreach (X3Sector sector in X3Galaxy.Instance.Sectors)
            {
                secid = "103" + sector.SectorID.Remove(0, 3);    // All the id's in this section start with 103. Weird.
                string val = template;
                val = val.Replace("{sys_name}", sector.SectorName);
                val = val.Replace("{sys_x}", sector.x.ToString());
                val = val.Replace("{sys_y}", sector.y.ToString());
                val = val.Replace("{sys_dejure}", X3Utils.GetFormattedRaceName(sector.SectorCreationData.DejureOwner));
                val = val.Replace("{sys_corp}", X3Utils.GetFormattedCompanyName(sector.SectorCreationData.Company));
                val = val.Replace("{sys_xenon}", X3Utils.GetFormattedAbnormalSignals(sector.SectorCreationData.Xenons));
                val = val.Replace("{sys_terran}", X3Utils.GetFormattedTerranMemory(sector.SectorCreationData.Terrans));
                val = val.Replace("{sys_population}", X3Utils.GetFormattedMaxPopulation(sector.SectorCreationData.Manpower));
                val = val.Replace("{sys_support}", X3Utils.GetFormattedStationSupport(sector.SectorCreationData.Support));
                val = val.Replace("{sys_research}", X3Utils.GetFormattedResearchRate(sector.SectorCreationData.Research));
                val = val.Replace("{sys_production}", X3Utils.GetFormattedFoodName((EFood)sector.SectorCreationData.Production));
                val = val.Replace("{sys_consumption}", X3Utils.GetFormattedFoodName((EFood)sector.SectorCreationData.Consumption));
                content.Add($"\t\t<t id=\"{secid}\">{SecurityElement.Escape(val)}</t>");
            }
            content.Add("\t</page>");

            // Section 3 is where actual USED values are stored for the settings.
            content.Add("\t<page id=\"9970\" title=\"Mayhem Galaxy Generator\">");
            content.Add($"\t\t<t id=\"1\">{(int)X3Galaxy.Instance.GalaxyCreationSettings.GalaxyExpansion}</t> <!-- Expansion (-1 Origin, 0 Early, 1 Average, 2 Advanced). -->");
            content.Add($"\t\t<t id=\"2\">{0}</t> <!-- Legacy dominance. -->");        // mayhem_galaxy.dominance  Not used in game.
            content.Add($"\t\t<t id=\"3\">{0}</t> <!-- Legacy minority. -->");        // mayhem_galaxy.minority   Not used in game.
            content.Add($"\t\t<t id=\"4\">{SecurityElement.Escape(X3Galaxy.Instance.GalaxyCreationSettings.GalaxyName)}</t> <!-- Galaxy name. IDs 5-40 form a 6x6 relation matrix in Argon, Boron, Split, Paranid, Teladi, Terran order. Values: -1 war, 0 dynamic, 1 alliance. -->");
            // 5-40 are relations.
            int id = 5;
            for (int x=1; x<7; x++)
            {
                for (int y=1; y<7; y++)
                {
                    content.Add($"\t\t<t id=\"{id}\">{X3Galaxy.Instance.GalaxyCreationSettings.Relations[x-1,y-1]}</t>");
                    id++;
                }
            }

            // These are not used in-game, but they are saved anyway for compatibility with other Mayhem versions.
            content.Add($"\t\t<t id=\"100\">{(X3Galaxy.Instance.GalaxyCreationSettings.ShatteredGalaxy ? 1 : 0)}</t> <!-- Legacy Shattered Galaxy flag. -->");
            var settings = X3Galaxy.Instance.GalaxyCreationSettings;
            int modifier = settings.SaboteurMode ? -1 : settings.ExtraSystemStats ? 1 : 0;
            content.Add($"\t\t<t id=\"101\">{modifier}</t> <!-- Sector stats: -1 Saboteur, 0 Normal, 1 Extra. -->");
            content.Add($"\t\t<t id=\"102\">{(X3Galaxy.Instance.GalaxyCreationSettings.ClusteredXenons ? 1 : 0)}</t> <!-- Clustered Xenons. -->");
            content.Add($"\t\t<t id=\"110\">{(X3Galaxy.Instance.GalaxyCreationSettings.HollowedGalaxy ? 1 : 0)}</t> <!-- Legacy Hollowed Galaxy. -->");
            content.Add($"\t\t<t id=\"111\">{(X3Galaxy.Instance.GalaxyCreationSettings.RandomDistribution ? 1 : 0)}</t> <!-- Legacy Random Distribution. -->");
            content.Add($"\t\t<t id=\"113\">{(X3Galaxy.Instance.GalaxyCreationSettings.LimitedEnclaves ? 1 : 0)}</t> <!-- Limited Enclaves. -->");


            X3Sector portalSec = X3Galaxy.Instance.Sectors.Find(item => item.IsMaelstromPortal);
            if (portalSec != null)
            {
                content.Add($"\t\t<t id=\"120\">{portalSec.x},{portalSec.y}</t> <!-- Optional Maelstrom position, zero-based X,Y. -->");     // Maelstrom startup X,Y if set at all.
            }

            if (X3Galaxy.Instance.GalaxyCreationSettings.PeacefulStart)
            {
                content.Add($"\t\t<t id=\"121\">{0}</t> <!-- Galaxy start (-1 Standard, 0 Peaceful, 1 Chaotic). -->");   
            }
            else if (X3Galaxy.Instance.GalaxyCreationSettings.ChaoticStart)
            {
                content.Add($"\t\t<t id=\"121\">{1}</t> <!-- Galaxy start (-1 Standard, 0 Peaceful, 1 Chaotic). -->");
            }
            else
            {
                content.Add($"\t\t<t id=\"121\">{-1}</t> <!-- Galaxy start (-1 Standard, 0 Peaceful, 1 Chaotic). -->");
            }


            // Now comes sector stats that are actually used.                                               
            foreach (X3Sector sector in X3Galaxy.Instance.Sectors)
            {
                // 102YYXX is how it's stored.
                // NOTE:  original author decided to reverse sector ID's X and Y coordinates for this section that he custom made.  Normally, it's "...YYXX", but here it's "...XXYY".  So we have to do the same when saving.
                string secidyy = sector.SectorID.Substring(3, 2);
                string secidxx = sector.SectorID.Substring(5, 2);
               
                content.Add($"\t\t<t id=\"{"1000" + secidxx + secidyy}\">{sector.SectorCreationData.DejureOwner}</t>");
                content.Add($"\t\t<t id=\"{"1001" + secidxx + secidyy}\">{sector.SectorCreationData.Smugglers}</t>");
                content.Add($"\t\t<t id=\"{"1002" + secidxx + secidyy}\">{sector.SectorCreationData.Xenons}</t>");
                content.Add($"\t\t<t id=\"{"1003" + secidxx + secidyy}\">{sector.SectorCreationData.Terrans}</t>");
                content.Add($"\t\t<t id=\"{"1004" + secidxx + secidyy}\">{sector.SectorCreationData.Research}</t>");
                content.Add($"\t\t<t id=\"{"1005" + secidxx + secidyy}\">{sector.SectorCreationData.Support}</t>");
                content.Add($"\t\t<t id=\"{"1006" + secidxx + secidyy}\">{sector.SectorCreationData.Manpower}</t>");
                content.Add($"\t\t<t id=\"{"1007" + secidxx + secidyy}\">{sector.SectorCreationData.Cluster}</t>");
                content.Add($"\t\t<t id=\"{"1008" + secidxx + secidyy}\">{sector.SectorCreationData.Production}</t>");
                content.Add($"\t\t<t id=\"{"1009" + secidxx + secidyy}\">{sector.SectorCreationData.Consumption}</t>");
                content.Add($"\t\t<t id=\"{"1010" + secidxx + secidyy}\">{sector.SectorCreationData.Company}</t>");
            }
            content.Add("\t</page>");

            content.Add("</language>");
            File.WriteAllLines(destination, content);
        }

        /// <summary>
        /// 8379-L044 seems to have some general text used in menu's and the startup screen of X3.  Here, looks like we just insert the galaxy name and that's it.
        /// </summary>
        /// <param name="src"></param>
        /// <param name="dest"></param>
        private void Create8379(string src, string dest)
        {
            List<string> template = File.ReadAllLines(src).ToList();
            List<string> content = new List<string>();

            string language = X3Utils.GetLocalizedText("language_id");

            // Add header
            content.Add("<?xml version=\"1.0\" encoding=\"utf-8\" ?>");
            content.Add($"<language id=\"{language}\">");
            // Content
            content.AddRange(template);

            string ver = X3Utils.GetVersion();
            for (int x=0; x < content.Count; x++)
            {
                content[x] = content[x].Replace("{galaxyname}", SecurityElement.Escape(X3Galaxy.Instance.GalaxyCreationSettings.GalaxyName) + " Azimuth v" + ver);
            }

            // and for some stupid reason, he already has the closing </language> marker in the template.. fail.
            File.WriteAllLines(dest, content);
        }


        /// <summary>
        /// The 00044.xml file is a combination of mayhem_data\template_00044.xml and some streaming voice data specific to the sectors we generated for this map.
        /// See AssignSystemNamesAndSoundToGeneratedSystems() in the main form to see how the sector names and voice data is loaded from the 2 templates mayhem 3 provided.
        /// </summary>
        /// <param name="src"></param>
        /// <param name="dest"></param>
        private void Create00044(string src, string dest)
        {
            List<string> template = File.ReadAllLines(src).ToList();
            List<string> content = new List<string>();

            string language = X3Utils.GetLocalizedText("language_id");

            // Add all stream="1" and "2" entries
            List<X3Sector> stream1Sectors = X3Galaxy.Instance.Sectors.FindAll(item => item.StreamID == 1);
            List<X3Sector> stream2Sectors = X3Galaxy.Instance.Sectors.FindAll(item => item.StreamID == 2);

            // Add a header. This is not included in the template.
            content.Add("<?xml version=\"1.0\" encoding=\"utf-8\" ?>");
            content.Add($"<language id=\"{language}\">");

            // Add the template data.
            content.AddRange(template);

            // Add stream 2
            content.Add("<page id=\"7\" stream=\"2\">");
            foreach(X3Sector sector in stream2Sectors)
            {
                content.Add($"\t<t id=\"{sector.SectorID}\" s=\"{sector.StreamLocation}\" l=\"{sector.StreamLength}\"/>");
            }
            content.Add("</page>");

            // Add stream 1
            content.Add("<page id=\"7\" stream=\"1\">");
            foreach (X3Sector sector in stream1Sectors)
            {
                content.Add($"\t<t id=\"{sector.SectorID}\" s=\"{sector.StreamLocation}\" l=\"{sector.StreamLength}\"/>");
            }
            content.Add("</page>");


            content.Add("</language>");
            // The template is an XML fragment. Parse it after adding the language root.
            var speech = XDocument.Parse(string.Join(Environment.NewLine, content), LoadOptions.PreserveWhitespace);
            speech.DescendantNodes().OfType<XComment>().Remove();
            speech.Save(dest, SaveOptions.DisableFormatting);
        }

        /// <summary>
        /// Creates the gamestarts.txt file which determines the player starting location and the actual type of M4 ship they get when they start.
        /// This uses 2 templates:
        /// 
        /// The first is template_gamestarts.xml   which has the raw template we fill in.
        /// The second is the gamestart_ships.json.  The first template has something like this in it:   <ship typename="{ship.argon.m4}"/>
        /// You actually look up that token inside the gamestart_ships.json file, to produce the actual ship:  SS_SH_A_M4.
        /// I think the author intended to allow the user to change their starting ship class, but they never added the capability in the generator.
        /// 
        /// TODO:  In phase 2, we will add the ability in the U.I. for the user to select their starting ship class from the list in this json file.
        /// 
        ///   <gamestart id="201" name="1. {race.argon}" description="Please read carefully the in-game Encyclopedia. For information about ship commands, type 'i' when highlighting a command. Many gameplay values can be edited in X3\addon\t\9972-L044.xml." difficulty="M4" image="" plot="0">
        ///     <player name = "" species="" gender="" age="{galaxyname}"/>
        ///     <sector x = "{sectorx.argon}" y="{sectory.argon}"/>
        ///     <ship typename = "{ship.argon.m4}" />
        ///   </ gamestart >
        /// 
        ///   <gamestart id="201" name="1. Argon" description="Please read carefully the in-game Encyclopedia. For information about ship commands, type 'i' when highlighting a command. Many gameplay values can be edited in X3\addon\t\9972-L044.xml." difficulty="M4" image="" plot="0">
        ///     <player name = "" species="" gender="" age="ZEROHOUR-1"/>
        ///         <sector x = "6" y="9"/>
        ///         <ship typename = "SS_SH_A_M4" />
        ///   </ gamestart >
        /// 
        /// </summary>
        /// <param name="template1">mayhem_data\\template_gamestarts.xml</param>
        /// <param name="template2">mayhem_data\\gamestart_ships.json</param>
        /// <param name="dest">\\addon\\types\\gamestarts.txt</param>
        private void CreateGameStarts(string template1, string template2, string dest)
        {
            Random r = new Random();
            string source = File.ReadAllText(template1);

            // Pretty simple for now.  Just randomly put start locations inside the proper owned space.

            // For each race, find a random location and use it.
            foreach (ERace race in Enum.GetValues(typeof(ERace)))
            {
                if (!X3Utils.RaceIsMain((int)race)) continue;
                List<X3Sector> racesectors = X3Galaxy.Instance.Sectors.FindAll(item => item.r == (int)race);
                X3Sector rnd = racesectors[r.Next(racesectors.Count)];
                string tokena = string.Empty;
                string tokenb = string.Empty;
                switch(race)
                {
                    case ERace.Argon:
                        tokena = "{sectorx.argon}";
                        tokenb = "{sectory.argon}";
                        source = source.Replace("{ship.argon.m4}", "SS_SH_A_M4");
                        source = source.Replace("{race.argon}", X3Utils.GetLocalizedText("{Argon}"));
                        break;
                    case ERace.Boron:
                        tokena = "{sectorx.boron}";
                        tokenb = "{sectory.boron}";
                        source = source.Replace("{ship.boron.m4}", "SS_SH_B_M4");
                        source = source.Replace("{race.boron}", X3Utils.GetLocalizedText("{Boron}"));
                        break;
                    case ERace.Split:
                        tokena = "{sectorx.split}";
                        tokenb = "{sectory.split}";
                        source = source.Replace("{ship.split.m4}", "SS_SH_S_M4");
                        source = source.Replace("{race.split}", X3Utils.GetLocalizedText("{Split}"));
                        break;
                    case ERace.Paranid:
                        tokena = "{sectorx.paranid}";
                        tokenb = "{sectory.paranid}";
                        source = source.Replace("{ship.paranid.m4}", "SS_SH_P_M4");
                        source = source.Replace("{race.paranid}", X3Utils.GetLocalizedText("{Paranid}"));
                        break;
                    case ERace.Teladi:
                        tokena = "{sectorx.teladi}";
                        tokenb = "{sectory.teladi}";
                        source = source.Replace("{ship.teladi.m4}", "SS_SH_T_M4");
                        source = source.Replace("{race.teladi}", X3Utils.GetLocalizedText("{Teladi}"));
                        break;
                    case ERace.Terran:
                        tokena = "{sectorx.terran}";
                        tokenb = "{sectory.terran}";
                        source = source.Replace("{ship.terran.m4}", "SS_SH_TR_M4");
                        source = source.Replace("{race.terran}", X3Utils.GetLocalizedText("{Terran}"));
                        break;
                    case ERace.Xenon:
                        tokena = "{sectorx.xenon}";
                        tokenb = "{sectory.xenon}";
                        source = source.Replace("{ship.xenon.m4}", "SS_SH_X_M4");
                        source = source.Replace("{race.xenon}", X3Utils.GetLocalizedText("{Xenon}"));
                        break;
                }

                // Azimuth 1.8.5: Fixed for Xenon Defect.
                int xindx;
                if (race == ERace.Terran)
                    xindx = 5;
                else if (race == ERace.Xenon)
                    xindx = 6;
                else
                    xindx = (int)race - 1;

                int x = X3Galaxy.Instance.GalaxyCreationSettings.StartSectors[xindx, 0];
                int y = X3Galaxy.Instance.GalaxyCreationSettings.StartSectors[xindx, 1];
                if (x == -1 || y == -1)       // for this race, means generate a random start location.
                {
                    source = source.Replace(tokena, rnd.x.ToString());
                    source = source.Replace(tokenb, rnd.y.ToString());
                }
                else
                {
                    source = source.Replace(tokena, x.ToString());      // Gamestarts keeps 1-based location for sector start.
                    source = source.Replace(tokenb, y.ToString());
                }

                source = source.Replace("{galaxyname}", SecurityElement.Escape(X3Galaxy.Instance.GalaxyCreationSettings.GalaxyName));

            }

            File.WriteAllText(dest, source);
        }

        /// <summary>
        /// Sorry for the crudeness..  I'm sure there's a pretty algorithm for all this somewhere.
        /// 
        /// TODO:  At some point, start using \mayhem_data\fog_presets.json, which has 5 parameter sets governing fog levels and fade-out distances for 5 user controlled fog levels.
        /// 
        /// Creates the /addon/types/Tbackgrounds.txt file from a template.
        /// The actual background file has alterations in it for Space particles (on/off) and Fog level (variable)
        /// 
        /// template:   0;0;0;0;0;0;0;bluedistance2;1;1;1;25;50;10;5;5;0;5;0; 7;0;0;0;0;50000000;60000000; 0;120;120;120;0;0;0;0;0;0;0;SS_BG_0;
        /// -particles: 0;0;0;0;0;0;0;bluedistance2;1;1;1; 0; 0; 0;0;0;0;0;0; 0;0;0;0;0;45000000;50000000; 0;120;120;120;0;0;0;0;0;0;0;SS_BG_0;
        /// +particles: 0;0;0;0;0;0;0;bluedistance2;1;1;1; 0; 0; 0;0;0;0;0;0; 0;0;0;0;0;45000000;50000000;80;120;120;120;0;0;0;0;0;0;0;SS_BG_0;
        /// +25% fog:   0;0;0;0;0;0;0;bluedistance2;1;1;1; 1; 1; 1;1;1;1;1;1;15;0;0;0;0;38250000;42500000;80;120;120;120;0;0;0;0;0;0;0;SS_BG_0;
        ///     "       0;0;0;0;0;0;0;bluedistance2;1;1;1; 1; 1; 1;1;1;1;1;1;17;0;0;0;0;37350000;41500000;80;120;120;120;0;0;0;0;0;0;0;SS_BG_0;
        ///     "       0;0;0;0;0;0;0;bluedistance2;1;1;1; 1; 1; 1;1;1;1;1;1;13;0;0;0;0;39150000;43500000;80;120;120;120;0;0;0;0;0;0;0;SS_BG_0;
        /// +50% fog:   0;0;0;0;0;0;0;bluedistance2;1;1;1; 1; 1; 1;1;1;1;1;1;17;0;0;0;0;37350000;41500000;80;120;120;120;0;0;0;0;0;0;0;SS_BG_0;
        ///     "       0;0;0;0;0;0;0;bluedistance2;1;1;1; 1; 1; 1;1;1;1;1;1;20;0;0;0;0;36000000;40000000;80;120;120;120;0;0;0;0;0;0;0;SS_BG_0;
        /// +75% fog:   0;0;0;0;0;0;0;bluedistance2;1;1;1; 1; 1; 1;1;1;1;1;1;69;0;0;0;0;13950000;15500000;80;120;120;120;0;0;0;0;0;0;0;SS_BG_0;
        ///      "      0;0;0;0;0;0;0;bluedistance2;1;1;1; 1; 1; 1;1;1;1;1;1;33;0;0;0;0;30150000;33500000;80;120;120;120;0;0;0;0;0;0;0;SS_BG_0;
        ///      "      0;0;0;0;0;0;0;bluedistance2;1;1;1; 1; 1; 1;1;1;1;1;1;54;0;0;0;0;20700000;23000000;80;120;120;120;0;0;0;0;0;0;0;SS_BG_0;
        ///      "      0;0;0;0;0;0;0;bluedistance2;1;1;1; 1; 1; 1;1;1;1;1;1;50;0;0;0;0;22500000;25000000;80;120;120;120;0;0;0;0;0;0;0;SS_BG_0;
        ///      "      0;0;0;0;0;0;0;bluedistance2;1;1;1; 1; 1; 1;1;1;1;1;1;44;0;0;0;0;25200000;28000000;80;120;120;120;0;0;0;0;0;0;0;SS_BG_0;
        /// +100% fog:  0;0;0;0;0;0;0;bluedistance2;1;1;1; 1; 1; 1;1;1;1;1;1;41;0;0;0;0;26550000;29500000;80;120;120;120;0;0;0;0;0;0;0;SS_BG_0;
        /// 
        /// 
        /// +75% fog(np)0;0;0;0;0;0;0;bluedistance2;1;1;1; 1; 1; 1;1;1;1;1;1;43;0;0;0;0;25650000;28500000; 0;120;120;120;0;0;0;0;0;0;0;SS_BG_0;
        ///                                                                                                ^ # of particles. (index 26) Always set to 80 apparently.
        ///                                                                  ^^ Fog Density (index 19)
        ///                                                                                 ^^ Fadeout start, stop (divide by 500 to get in Meters, which is displayed in X3 editor) (index 24,25)
        ///     Default fadeout start = 450000000 (90k meters)
        ///     Default fadeout stop =  50000000 (100k meters)
        /// 
        ///     From Observations of what the old generator did:
        /// 
        ///    75% fog                                                                        
        ///    fog density min      25
        ///    fog density max      60
        ///    fadeout start min meters 36000
        ///                  max meters 66750       (multiply by 500 to get stored value)
        ///    
        ///    100% fog
        ///    fog density min      35
        ///    fog density max      79
        ///    fadeout start min meters 18900       (fadeout stop values are 11% higher than start values.)
        ///                  max meters 55200      
        ///    
        ///    fadeout stop is 11.1% more than start roughly.
        ///     
        /// </summary>
        /// <param name="src"></param>
        /// <param name="dest"></param>
        private void CreateBackgrounds(string src, string dest)
        {
            Random r = new Random();
            int fadeoutstartmin = 45000000;      // default for 0% fog.  (90k meters)
            int fadeoutstartmax = 50000000;
            int fadeoutstart, fadeoutend;
            // Load source template.
            List<string> srcTemplates = File.ReadAllLines(src).ToList();
            List<string> dstTemplates = new List<string>();

            int foglevelpercent = X3Galaxy.Instance.GalaxyCreationSettings.FogLevelPercent;

            int fogdensitymin = (35 * foglevelpercent) / 100;
            int fogdensitymax = (79 * foglevelpercent) / 100;

            if (foglevelpercent == 100)       // 100% fog
            {
                fadeoutstartmin = 18900 * 500;       
                fadeoutstartmax = 55200 * 500;
            }
            else if (foglevelpercent == 75)  // 75% fog
            {
                fadeoutstartmin = 36000 * 500;
                fadeoutstartmax = 75000 * 500;
            }
            else if (foglevelpercent == 50)
            {
                fadeoutstartmin = 54000 * 500;
                fadeoutstartmax = 80000 * 500;
            }
            else if (foglevelpercent == 25)
            {
                fadeoutstartmin = 72000 * 500;
                fadeoutstartmax = 85500 * 500;
            }

            // Write this odd value to top of backgrounds file.  Not sure what the 25 stands for.
            // 25;248;
            dstTemplates.Add($"25;{srcTemplates.Count};");

            // Alter entries
            foreach (string srcTemplate in srcTemplates)
            {
                string[] entries = srcTemplate.Split(';');

                // Azimuth 2.0: Space particles are independent of nebula dust.
                entries[26] = X3Galaxy.Instance.GalaxyCreationSettings.UseParticles ? "80" : "0";

                // The original template determines whether dust is supported.
                int templateDustInstances = int.Parse(entries[19]);
                bool enableDust = foglevelpercent > 0 && templateDustInstances > 0;
                bool hasSelectableDustPart = false;

                // Preserve the template's original dust-body weights.
                for (int x = 11; x < 19; x++)
                {
                    int templateWeight = int.Parse(entries[x]);

                    if (!enableDust || templateWeight <= 0)
                    {
                        entries[x] = "0";
                    }
                    else
                    {
                        hasSelectableDustPart = true;
                    }
                }

                // Randomize density only for dust-enabled backgrounds.
                entries[19] = enableDust && hasSelectableDustPart
                    ? r.Next(fogdensitymin, fogdensitymax).ToString()
                    : "0";


                if (foglevelpercent == 0)
                {
                    fadeoutstart = fadeoutstartmin;
                    fadeoutend = fadeoutstartmax;
                }
                else
                {
                    fadeoutstart = r.Next(fadeoutstartmin, fadeoutstartmax);
                    fadeoutend = (int)(fadeoutstart * 1.1);
                }

                // Preserve existing fog fadeout behavior.
                entries[24] = fadeoutstart.ToString();
                entries[25] = fadeoutend.ToString();

                // Save the generated background.
                dstTemplates.Add(string.Join(";", entries));
            }

            // Save dstTemplates to dest file.
            File.WriteAllLines(dest, dstTemplates);
        }

        private void btnRandomName_Click(object sender, EventArgs e)
        {
            tbGalaxyName.Text = X3Utils.GetRandomString(3) + "-" + X3Utils.GetRandomNumber(2);
        }


        /// <summary>
        /// Sets selected Galaxy as active and copies galaxy and save file.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void btnSetGalaxyAsActive_Click(object sender, EventArgs e)
        {
            if (lbAvailableGalaxies.SelectedItem == null)
            {
                Message(X3Utils.Ui("Persist.PleaseSelectAMapToActivate"));
                return;
            }

            bool success = ActivateMap(SelectedGalaxyName, switchLiveSaves: true);
            LoadSavedGalaxiesList();

            if (success)
            {
                Message(X3Utils.Ui("Persist.IsNowTheActiveMapInMayhem", GetActiveMap()));
            }
        }

        // Use the activation transaction for both outgoing and incoming slots so partial switches can be undone.
        private void SwitchSaveSlots(GalaxyFileTransaction tx, LiveSaveOwner outgoing, LiveSaveOwner incoming)
        {
            string[] live = Directory.GetFiles(m_X3SaveFolder, "*.sav");

            if (outgoing == null && live.Length != 0)
                throw new InvalidOperationException(
                    X3Utils.Ui("Persist.TheSharedSaveFolderContainsSavesWhose.Message"));

            string incomingFolder = SaveBackupFolder(incoming);
            string[] restore = Directory.Exists(incomingFolder)
                ? Directory.GetFiles(incomingFolder, "*.sav")
                : new string[0];

            if (outgoing != null)
            {
                string outgoingFolder = SaveBackupFolder(outgoing);

                if (Directory.Exists(outgoingFolder))
                {
                    foreach (string old in Directory.GetFiles(outgoingFolder, "*.sav"))
                    {
                        string liveFile = Path.Combine(m_X3SaveFolder, Path.GetFileName(old));
                        if (!File.Exists(liveFile))
                            tx.Remove(old);
                    }
                }

                foreach (string file in live)
                    tx.Copy(file, Path.Combine(outgoingFolder, Path.GetFileName(file)));
                // Remember even an empty archive so stale legacy slots do not reappear.
                WriteLiveOwner(tx, Path.Combine(outgoingFolder, "owner.json"), outgoing);
            }

            foreach (string file in live)
            {
                string replacement = Path.Combine(incomingFolder, Path.GetFileName(file));
                if (!File.Exists(replacement))
                    tx.Remove(file);
            }

            foreach (string file in restore)
                tx.Copy(file, Path.Combine(m_X3SaveFolder, Path.GetFileName(file)));
        }

        /// <summary>
        /// Disables the legacy sound file.
        /// </summary>
        private void DisableLegacySoundFile()
        {
            string language = X3Utils.GetLocalizedText("language_id_file");
            if (string.IsNullOrWhiteSpace(language))
            {
                NativeTaskDialog.Show(this, X3Utils.Ui("Persist.UnableToDetermineTheSpeechFileLanguage"), X3Utils.Ui("Persist.SpeechIndexWarning"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning, width: 260);
                return;
            }

            string packedFile = Path.Combine(
                m_CurX3RootFolder, "addon", "mov", $"000{language}.pck");

            if (!File.Exists(packedFile))
                return;

            try
            {
                // Archive the original outside the active game directory.
                string backupFolder = Path.Combine(
                    m_CurX3RootFolder, "Azimuth_Backups", "Speech");

                Directory.CreateDirectory(backupFolder);

                // A timestamp identifies the backup.
                string backupName = $"000{language}_{DateTime.UtcNow:yyyyMMdd_HHmmssfff}.pck";
                string backupFile = Path.Combine(backupFolder, backupName);
                File.Move(packedFile, backupFile);

                Message(X3Utils.Ui("Persist.ArchivedLegacySpeechFile", Path.GetFileName(packedFile)));
                Message($"Backup: {backupFile}");
            }
            catch (Exception ex)
            {
                NativeTaskDialog.Show(this, X3Utils.Ui("Persist.CouldNotDisableTheLegacySpeechFile.Message", ex.Message), X3Utils.Ui("Persist.SpeechIndexWarning"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning, width: 320);
            }
        }


        /// <summary>
        /// Activates a saved galaxy and, when switching galaxies, backs up/restores its savegames.
        /// A successful result means file operations completed, not that the game was tested.
        /// </summary>
        private bool ActivateMap(string mapname, bool switchLiveSaves)
        {
            try
            {

                string[] files = GalaxyFiles();
                string source = Path.Combine(m_CurX3RootFolder, "mayhem_galaxies", mapname);

                // Check the source before touching any savegames.
                if (!Directory.Exists(source))
                {
                    NativeTaskDialog.Show(this, X3Utils.Ui("Persist.GalaxyFolderNotFound", source), X3Utils.Ui("Dialog.ActivateGalaxy"),
                        MessageBoxButtons.OK, MessageBoxIcon.Warning, width: 320);
                    return false;
                }

                string universeFile = Path.Combine(source, "addon", "maps", "x3_universe.xml");
                ValidateGalaxyFiles(source, files, mapname);

                // Validate activation.
                X3Galaxy savedGalaxy = new X3Galaxy(0, 0);
                savedGalaxy.LoadFrom_X3_Universe_XML(universeFile);

                savedGalaxy.LoadFrom_X3_Universe_Settings(Path.Combine(source, "GalaxySettings.json"));
                string language = X3Utils.GetLocalizedText("language_id_file");
                savedGalaxy.Load9970_XML(Path.Combine(source, "addon", "t", "9970-L0" + language + ".xml"));
                // Legacy ZMap/Azimuth maps have no TerritorySeeds metadata and were generated before the modern ownership, Xenon share, and 4-enclave rules.
                // Do not reject an existing playable galaxy for breaking rules that did not exist when it was generated.
				// Still validate all required source files, XML, and reciprocal gate-network connectivity.
                bool legacyGalaxy = savedGalaxy.GalaxyCreationSettings.TerritorySeeds == null;
                int requiredEnclaves = legacyGalaxy
                    ? 1 // ZMap's original HasUnknownEnclave requirement
                    : TerritoryPlanner.RequiredUnknownEnclaves(savedGalaxy.GalaxyCreationSettings.ChaoticStart);
                bool hasUnknownEnclave = savedGalaxy.Sectors.Count(
                    sector => (ERace)sector.r == ERace.Unknown && sector.Gates.Count == 1) >= requiredEnclaves;

                if (!legacyGalaxy)
                {
                    string reason = new GalaxyEditRules(savedGalaxy).CurrentError();
                    if (reason != null)
                    {
                        NativeTaskDialog.Show(this, X3Utils.Ui(reason), X3Utils.Ui("Persist.InvalidGalaxy"),
                            MessageBoxButtons.OK, MessageBoxIcon.Warning, width: 260);
                        return false;
                    }
                }
                GateNetworkReport network = savedGalaxy.AnalyzeGateNetwork();

                if (!hasUnknownEnclave || network.GatelessSectors > 0 || network.OutsideLargestNetwork > 0 || network.MissingDestinations > 0 || network.MissingReturnGates > 0)
                {
                    NativeTaskDialog.Show(this, X3Utils.Ui("Persist.TheSavedGalaxyFailedValidationAndCannot"), X3Utils.Ui("Persist.InvalidGalaxy"),
                        MessageBoxButtons.OK, MessageBoxIcon.Warning, width: 260);

                    return false;
                }


                var target = OwnerFor(mapname);
                var outgoing = switchLiveSaves ? ReadLiveOwner() : null;
                bool changeOwner = switchLiveSaves && !SameOwner(outgoing, target);
                string legacyImport = null;
                if (changeOwner)
                {
                    if (outgoing == null && Directory.GetFiles(m_X3SaveFolder, "*.sav").Length > 0)
                    {
                        NativeTaskDialog.Show(this, X3Utils.Ui("Persist.OpenAzimuthForTheInstallationThatOwns.Message"), X3Utils.Ui("Dialog.ActivateGalaxy"),
                            MessageBoxButtons.OK, MessageBoxIcon.Warning, width: 300);
                        return false;
                    }

                    string oldFolder = Path.Combine(m_X3SaveFolder, "backup_" + mapname);
                    string scoped = SaveBackupFolder(target);
                    bool hasScopedBackup = File.Exists(Path.Combine(scoped, "owner.json")) ||
                        (Directory.Exists(scoped) && Directory.GetFiles(scoped, "*.sav").Length > 0);
                    if (!hasScopedBackup && Directory.Exists(oldFolder) && Directory.GetFiles(oldFolder, "*.sav").Length > 0)
                    {
                        string question = X3Utils.Ui("Persist.LegacyBackup.Message", oldFolder, mapname, target.InstallRoot);
                        if (NativeTaskDialog.Show(this, question, X3Utils.Ui("Dialog.ActivateGalaxy"),
                            MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2, mainInstruction: X3Utils.Ui("Dialog.LegacyBackupQuestion"), width: 340) != DialogResult.Yes)
                            return false;
                        legacyImport = oldFolder;
                    }
                }

                // Keep additional payload files supplied with a saved galaxy.
                string prefix = source.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                string[] payload = Directory.GetFiles(source, "*", SearchOption.AllDirectories)
                    .Select(path => path.Substring(prefix.Length))
                    .Where(path => !string.Equals(path, "GalaxySettings.json", StringComparison.OrdinalIgnoreCase))
                    .Where(path => !Regex.IsMatch(path, @"\.azimuth-[0-9a-f]{32}$", RegexOptions.IgnoreCase))
                    .ToArray();

                GalaxyFileTransaction.Run(tx =>
                {
                    CopyGalaxyFiles(tx, payload, source, m_CurX3RootFolder);
                    if (changeOwner)
                    {
                        if (legacyImport != null)
                        {
                            string scoped = SaveBackupFolder(target);
                            foreach (string file in Directory.GetFiles(legacyImport, "*.sav"))
                                tx.Copy(file, Path.Combine(scoped, Path.GetFileName(file)));
                        }
                        SwitchSaveSlots(tx, outgoing, target);
                        WriteLiveOwner(tx, OwnerFile, target);
                    }
                    string legacy = Path.Combine(m_CurX3RootFolder, "Mayhem Galaxy Generator.exe");
                    if (File.Exists(legacy))
                        tx.Remove(legacy);
                    tx.Copy(Path.Combine(source, "GalaxySettings.json"), Path.Combine(m_CurX3RootFolder, "GalaxySettings.json"));
                });
                DisableLegacySoundFile(); // Warns separately if the packed speech file cannot be archived.
                return true;
            }
            catch (Exception ex)
            {
                NativeTaskDialog.Show(this, X3Utils.Ui("Persist.CouldNotActivateGalaxy", mapname, ex.Message), X3Utils.Ui("Persist.GalaxyActivationFailed"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error, width: 320);
                return false;
            }
        }


        private void lbAvailableGalaxies_SelectedValueChanged(object sender, EventArgs e)
        {
            if (lbAvailableGalaxies.SelectedItem == null) return;
            tbGalaxyName.Text = SelectedGalaxyName;
        }

        private void btnDeleteGalaxy_Click(object sender, EventArgs e)
        {
            if (lbAvailableGalaxies.SelectedItem == null)
            {
                Message(X3Utils.Ui("Persist.PleaseSelectAMapToDelete"));
                return;
            }

            string selectedGalaxyName = SelectedGalaxyName;

            // Do not delete the currently active galaxy.
            if (string.Equals(selectedGalaxyName, GetActiveMap(),
                StringComparison.OrdinalIgnoreCase))
            {
                NativeTaskDialog.Show(this, X3Utils.Ui("Persist.YouCannotDeleteTheActiveGalaxyActivate"), X3Utils.Ui("Persist.CannotDeleteGalaxy"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning, width: 260);
                return;
            }

            string pathToDelete = Path.Combine(
                m_CurX3RootFolder, "mayhem_galaxies", selectedGalaxyName);

            if (!Directory.Exists(pathToDelete))
            {
                Message(X3Utils.Ui("Persist.GalaxyFolderDoesNotExist", pathToDelete));
                return;
            }

            // Ask if they are sure first!
            string msg = X3Utils.Ui("Persist.ConfirmDeleteMap", selectedGalaxyName);

            if (NativeTaskDialog.Show(this, msg, X3Utils.Ui("Dialog.SaveLoad"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2, mainInstruction: X3Utils.Ui("Dialog.DeleteGalaxyQuestion"), width: 300) != DialogResult.Yes)
            {
                return;
            }

            try
            {
                Directory.Delete(pathToDelete, true);
            }
            catch (Exception ex)
            {
                Message(X3Utils.Ui("Persist.ErrorDeletingGalaxy", selectedGalaxyName, ex.Message));
                return;
            }

            Message(X3Utils.Ui("Persist.SuccessfullyDeletedGalaxy", selectedGalaxyName));

            // Preserve existing savegame backups.
            string backupFolder = SaveBackupFolder(OwnerFor(selectedGalaxyName));

            if (Directory.Exists(backupFolder))
                Message(X3Utils.Ui("Persist.SavegameBackupPreservedAt", backupFolder));

            LoadSavedGalaxiesList();
        }
    }
}
