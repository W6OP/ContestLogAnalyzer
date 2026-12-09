using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using W6OP.CallParser;
using W6OP.PrintEngine;

namespace W6OP.ContestLogAnalyzer
{
    /// <summary>
    /// Drop or browse for a folder of logs.
    /// Work out the contest, session and year from the logs.
    /// Load the logs that belong to that contest and list the ones that need fixing.
    /// The user can leave logs out with the Include check box.
    /// Analyze the included logs.
    /// Calculate scores.
    /// </summary>
    public partial class MainForm : Form
    {
        // Constants to define the folders required by the application
        private const string LOG_ANALYSER_WORKING_FOLDER_PATH = @"Working";
        private const string LOG_ANALYSER_INSPECT_FOLDER_PATH = @"Inspect";
        private const string LOG_ANALYSER_REPORT_FOLDER_PATH = @"Report";
        private const string LOG_ANALYSER_REVIEW_FOLDER_PATH = @"Review";
        private const string LOG_ANALYSER_SCORE_FOLDER_PATH = @"Score";

        // set the actual folders to use
        private readonly string BaseWorkingFolder = LOG_ANALYSER_WORKING_FOLDER_PATH;
        private readonly string BaseInspectFolder = LOG_ANALYSER_INSPECT_FOLDER_PATH;
        private readonly string BaseReportFolder = LOG_ANALYSER_REPORT_FOLDER_PATH;
        private readonly string BaseReviewFolder = LOG_ANALYSER_REVIEW_FOLDER_PATH;
        private readonly string BaseScoreFolder = LOG_ANALYSER_SCORE_FOLDER_PATH;

        private string WorkingFolder = null;
        private string InspectFolder = null;
        private string ReportFolder = null;
        private string ReviewFolder = null;
        private string ScoreFolder = null;
        private string LogSourceFolder = null;
        // <output folder><CONTEST>_<Year>[<Session>], set when logs are loaded
        private string BaseFolder = null;

        private LogProcessor LogProcessor;
        private LogAnalyzer LogAnalyser;
        private ScoreCWOpen CWOpen;
        private ScoreHQP HQP;
        private PrintManager PrintManager;
        private PrefixFileParser PrefixFileParser;
        private CallLookUp CallLookUp;
        private Task PrefixListTask;

        /// <summary>
        /// The QRZ.com session for station lookups. The program needs a QRZ.com
        /// logon to run; it is made when the window opens (EnsureQrzLogonAsync).
        /// The credentials stay in memory for automatic re-logon; the session key
        /// is never saved.
        /// </summary>
        private readonly QrzSession QrzSession = new QrzSession();
        private string QrzUserId;

        /// <summary>
        /// The logs being analyzed and scored: the loaded logs the user left included.
        /// </summary>
        private List<ContestLog> ContestLogs = new List<ContestLog>();

        /// <summary>
        /// Every log that loaded, in load order, included or not.
        /// </summary>
        private List<ContestLog> LoadedLogs = new List<ContestLog>();

        private Session Session = Session.Session_0;
        private ContestName ActiveContest;
        private int ContestYear = DateTime.UtcNow.Year;

        // what was worked out from the logs in the folder
        private DetectionResult Detection;
        private readonly List<LogEntry> LogEntries = new List<LogEntry>();

        // 0 = nothing loaded, 1 = loaded, 2 = analyzed, 3 = scored
        private int WorkflowStage = 0;
        private bool Busy = false;
        private bool AnalysisStarted = false;
        private bool PopulatingLogList = false;
        private readonly string StartupFolder;

        /// <summary>
        /// How a log in the folder was handled.
        /// </summary>
        private enum LogEntryKind
        {
            /// <summary>Waiting to be loaded.</summary>
            Pending,
            /// <summary>Loaded and can be analyzed.</summary>
            Loaded,
            /// <summary>Missing or different CONTEST: header. Must be corrected or excluded.</summary>
            ImportProblem,
            /// <summary>Could not be used; a copy is in the Inspect folder.</summary>
            AutoExcluded,
            /// <summary>Not loaded because the contest or session could not be determined.</summary>
            NotLoaded
        }

        /// <summary>
        /// One row of the Log status list.
        /// </summary>
        private class LogEntry
        {
            public FileInfo File;
            public LogEntryKind Kind;
            public string Message;
            public ContestLog Log;
            public bool Included;
            public bool HasWarning;
            /// <summary>Shown in red: a header value is not valid.</summary>
            public bool HasError;

            public string FileName => File.Name;

            /// <summary>
            /// The user can change Include only for logs that loaded or that have import problems.
            /// </summary>
            public bool CanToggle => Kind == LogEntryKind.Loaded || Kind == LogEntryKind.ImportProblem;
        }

        #region Load and Initialize

        /// <summary>
        /// Constructor.
        /// </summary>
        public MainForm() : this(null)
        {
        }

        /// <summary>
        /// Constructor. A folder given on the command line is loaded when the window opens.
        /// </summary>
        public MainForm(string startupFolder)
        {
            InitializeComponent();

            StartupFolder = startupFolder;

            // Windows Forms scales control sizes but not list column widths
            ScaleListColumns(DeviceDpi / 96f);
            DpiChanged += (s, e) => ScaleListColumns((float)e.DeviceDpiNew / e.DeviceDpiOld);

            UpgradeSettings();
            RestoreWindowBounds();
            FormClosing += MainForm_FormClosing;
        }

        /// <summary>
        /// Multiply the column widths of every list by factor.
        /// </summary>
        private void ScaleListColumns(float factor)
        {
            if (factor == 1f)
            {
                return;
            }

            foreach (ListView listView in new ListView[] { ListViewLoad, ListViewAnalysis, ListViewScore, ListViewCompare, ListViewLogSearch })
            {
                foreach (ColumnHeader column in listView.Columns)
                {
                    column.Width = (int)Math.Round(column.Width * factor);
                }
            }
        }

        /// <summary>
        /// User settings are stored per version, so a new version starts with
        /// defaults. On the first run of a new version copy the previous
        /// version's settings forward. UpgradeRequired defaults to true, so it
        /// is only true when this version has no saved settings yet.
        /// </summary>
        private void UpgradeSettings()
        {
            if (Properties.Settings.Default.UpgradeRequired)
            {
                Properties.Settings.Default.Upgrade();
                Properties.Settings.Default.UpgradeRequired = false;
                Properties.Settings.Default.Save();
            }
        }

        /// <summary>
        /// Put the window back where it was when the app was last closed.
        /// The first time (nothing saved) the designer size and position are used.
        /// The saved position is skipped if its title bar would not be on any
        /// connected screen, e.g. after a monitor was unplugged.
        /// Bounds are in pixels, so they are converted if the display scaling
        /// changed since they were saved. Versions before 3.0 did not record
        /// the DPI; they ran unscaled, which is 96 DPI.
        /// </summary>
        private void RestoreWindowBounds()
        {
            Rectangle bounds = Properties.Settings.Default.WindowBounds;

            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return;
            }

            int savedDpi = Properties.Settings.Default.WindowDpi > 0 ? Properties.Settings.Default.WindowDpi : 96;
            if (savedDpi != DeviceDpi)
            {
                float factor = (float)DeviceDpi / savedDpi;
                bounds = new Rectangle((int)Math.Round(bounds.X * factor), (int)Math.Round(bounds.Y * factor),
                    (int)Math.Round(bounds.Width * factor), (int)Math.Round(bounds.Height * factor));
            }

            Rectangle titleBar = new Rectangle(bounds.X, bounds.Y, bounds.Width, SystemInformation.CaptionHeight);

            if (!Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(titleBar)))
            {
                return;
            }

            StartPosition = FormStartPosition.Manual;
            Bounds = bounds;

            if (Properties.Settings.Default.WindowMaximized)
            {
                WindowState = FormWindowState.Maximized;
            }
        }

        /// <summary>
        /// Save the window size and position for the next run.
        /// If the window is maximized or minimized, save its normal size.
        /// </summary>
        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            Properties.Settings.Default.WindowMaximized = WindowState == FormWindowState.Maximized;
            Properties.Settings.Default.WindowBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            Properties.Settings.Default.WindowDpi = DeviceDpi;
            Properties.Settings.Default.Save();
        }

        /// <summary>
        /// Form load event handler.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void MainForm_Load(object sender, EventArgs e)
        {
            // get the version number
            Assembly asm = Assembly.GetExecutingAssembly();
            AssemblyName an = asm.GetName();
            string version = an.Version.Major + "." + an.Version.Minor + "." + an.Version.Build + "." + an.Version.Revision;
            Text = "W6OP Contest Log Analyzer (" + version + ")";

            if (LogProcessor == null)
            {
                LogProcessor = new LogProcessor();
                LogProcessor.OnProgressUpdate += LogProcessor_OnProgressUpdate;
            }

            if (LogAnalyser == null)
            {
                LogAnalyser = new LogAnalyzer();
                LogAnalyser.OnProgressUpdate += LogAnalyser_OnProgressUpdate;
            }

            foreach (ListView listView in new ListView[] { ListViewLoad, ListViewAnalysis, ListViewScore, ListViewCompare, ListViewLogSearch })
            {
                Theme.UseExplorerStyle(listView);
            }

            ListViewLoad.Resize += (s, args) => FillLastColumn(ListViewLoad);
            FillLastColumn(ListViewLoad);

            // the line under the contest details wraps to the width of the card
            TableLayoutDetails.SizeChanged += (s, args) => FitRuleLabel();
            FitRuleLabel();

            TabControlMain.SelectTab(TabPageLogStatus);

            LoadResourceFiles();

            UpdateDetails();
            UpdateWorkflow();
        }

        /// <summary>
        /// Load a folder passed on the command line.
        /// </summary>
        private async void MainForm_Shown(object sender, EventArgs e)
        {
            // the program needs a QRZ.com logon to run
            if (!await EnsureQrzLogonAsync())
            {
                Close();
                return;
            }

            if (!string.IsNullOrEmpty(StartupFolder) && Directory.Exists(StartupFolder))
            {
                OpenLogFolder(StartupFolder);
            }
        }

        /// <summary>
        /// Log on to QRZ.com with the logon saved in Windows Credential Manager.
        /// If there is none, or QRZ.com doesn't accept it, ask for one.
        /// </summary>
        /// <returns>False if the user cancelled, so the program can't run.</returns>
        private async Task<bool> EnsureQrzLogonAsync()
        {
            string userId = null;
            string message = null;
            bool saved = false;

            try
            {
                saved = QrzCredentialStore.TryRead(out userId, out string password);

                if (saved)
                {
                    UpdateLabel("Logging on to QRZ.com");
                    UseWaitCursor = true;
                    try
                    {
                        await Task.Run(() => QrzSession.Logon(userId, password));
                    }
                    finally
                    {
                        UseWaitCursor = false;
                        UpdateLabel("");
                    }

                    SetQrzUser(userId);
                    return true;
                }
            }
            catch (QrzException ex)
            {
                message = "The saved logon didn't work. " + QrzLogonForm.DescribeError(ex);
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                message = "The saved logon could not be read from Windows Credential Manager: " + ex.Message;
            }

            while (true)
            {
                if (ShowQrzLogon(userId, message))
                {
                    return true;
                }

                if (MessageBox.Show(this, "The analyzer needs a QRZ.com logon to run. Close the program?",
                    "QRZ.com", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    return false;
                }

                message = null;
            }
        }

        /// <summary>
        /// Show the QRZ.com logon dialog.
        /// </summary>
        /// <returns>True if QRZ.com accepted a logon.</returns>
        private bool ShowQrzLogon(string userId, string message)
        {
            using (QrzLogonForm form = new QrzLogonForm(QrzSession, userId, message))
            {
                if (form.ShowDialog(this) != DialogResult.OK)
                {
                    return false;
                }

                SetQrzUser(form.UserId);
                return true;
            }
        }

        private void SetQrzUser(string userId)
        {
            QrzUserId = userId;
            ButtonQrzLogon.Text = "QRZ.com: " + userId.ToUpperInvariant();
        }

        /// <summary>
        /// Log on to QRZ.com with another account, or change what is remembered.
        /// Cancelling keeps the current logon.
        /// </summary>
        private void ButtonQrzLogon_Click(object sender, EventArgs e)
        {
            ShowQrzLogon(QrzUserId, null);
        }

        /// <summary>
        /// Stretch the last column to the width of the list.
        /// </summary>
        private static void FillLastColumn(ListView listView)
        {
            if (listView.Columns.Count == 0)
            {
                return;
            }

            int others = 0;
            for (int i = 0; i < listView.Columns.Count - 1; i++)
            {
                others += listView.Columns[i].Width;
            }

            // leave room for the vertical scroll bar so no horizontal one appears
            listView.Columns[listView.Columns.Count - 1].Width = Math.Max(listView.LogicalToDeviceUnits(200),
                listView.ClientSize.Width - others - SystemInformation.GetVerticalScrollBarWidthForDpi(listView.DeviceDpi) - listView.LogicalToDeviceUnits(4));
        }

        private void FitRuleLabel()
        {
            int width = TableLayoutDetails.ClientSize.Width - TableLayoutDetails.Padding.Horizontal;
            if (width > 100 && LabelRule.MaximumSize.Width != width)
            {
                LabelRule.MaximumSize = new Size(width, 0);
            }
        }

        private void LoadPrefixList()
        {
            PrefixFileParser = new PrefixFileParser();
            PrefixFileParser.ParsePrefixFile("");
            CallLookUp = new CallLookUp(PrefixFileParser, QrzSession);

            LogAnalyser.CallLookUp = CallLookUp;
            LogProcessor.CallLookUp = CallLookUp;
        }

        /// <summary>
        /// Adding support for Kansas and Ohio QSO parties. This will also be
        /// useful for the HQP
        ///
        /// Load embedded resorces with valid county abbreviations for Kansas
        /// and Ohio. Create a collection of the abbreviations and names.
        ///
        /// If a call comes in, look at the suffix and if it matches one of
        /// these we know for sure where it is from.
        ///
        /// Some call prefixes are one and some two letters and a number and some are
        /// two letters ie. M = England
        ///
        /// some - KC6/E,East Caroline have / in them
        ///
        /// VRA-VRZ  Now China
        /// VR(alpha) is China VR(int) is other
        ///
        /// KG4,USA OR Guantanamo Bay
        /// Single letter suffixes KG4x and three letter suffixes KG4xxx can be
        /// issued anywhere in the USA fourth call district, and used anywhere
        /// in the United States.
        /// Two letter suffixes KG4xx are issued for Guantanamo Bay.
        ///
        /// May need to use something else for state prefixes - hashset can't have dupes
        /// </summary>
        private void LoadResourceFiles()
        {
            var assembly = Assembly.GetExecutingAssembly();

            LoadOhioCounties(assembly);
            LoadKansasCounties(assembly);
            LoadCountryPrefixes(assembly);
            LoadHQPGrids(assembly);
            LoadULSData(assembly);
        }

        /// <summary>
        /// Load the ULS downloaded data.
        /// </summary>
        /// <param name="assembly">Assembly</param>
        private void LoadULSData(Assembly assembly)
        {
            Dictionary<string, string> ULSStateData = new Dictionary<string, string>(900000);
            string line;
            string[] ulsData = new string[2];

            string resourceName = assembly.GetManifestResourceNames()
                          .Single(str => str.EndsWith("EmbedULSCallData.txt"));

            using (Stream stream = assembly.GetManifestResourceStream(resourceName))
            using (StreamReader reader = new StreamReader(stream))
            {
                while ((line = reader.ReadLine()) != null)
                {
                    ulsData = line.Split('|');
                    ULSStateData.Add(ulsData[0], ulsData[1]);
                }
            }
            LogProcessor.ULSStateData = ULSStateData;
        }

        /// <summary>
        /// Load the grid square to state file.
        /// </summary>
        /// <param name="assembly">Assembly</param>
        private void LoadHQPGrids(Assembly assembly)
        {
            Dictionary<string, List<string>> GridSquares = new Dictionary<string, List<string>>(1000);
            string[] grids = new string[3];
            string line;

            string resourceName = assembly.GetManifestResourceNames()
                          .Single(str => str.EndsWith("EmbedHQPGrids.csv"));

            using Stream stream = assembly.GetManifestResourceStream(resourceName);
            using StreamReader reader = new StreamReader(stream);
            List<string> gridList;
            string key;

            while ((line = reader.ReadLine()) != null)
            {
                grids = line.Split(',');
                key = grids[0];

                grids = grids.Skip(1).ToArray();
                grids = grids.Where(x => !string.IsNullOrEmpty(x)).ToArray();
                gridList = grids.ToList();

                GridSquares.Add(key, gridList);
            }

            LogProcessor.GridSquares = GridSquares;
        }

        /// <summary>
        /// Load the country prefixes.
        /// </summary>
        /// <param name="assembly">Assembly</param>
        private void LoadCountryPrefixes(Assembly assembly)
        {
            string resourceName = assembly.GetManifestResourceNames()
                          .Single(str => str.EndsWith("EmbedCountryPrefixes.txt"));

            using Stream stream = assembly.GetManifestResourceStream(resourceName);
            using StreamReader reader = new StreamReader(stream);
            string result = reader.ReadToEnd();
            result = result.Replace("\r\n", "|");

            LogProcessor.CountryPrefixes = (Lookup<string, string>)result.Split('|').Select(x => x.Split(',')).ToLookup(x => x[0], x => x[1]);
        }

        /// <summary>
        /// Load the list of Kansas counties.
        /// </summary>
        /// <param name="assembly">Assembly</param>
        private void LoadKansasCounties(Assembly assembly)
        {
            string resourceName = assembly.GetManifestResourceNames()
                           .Single(str => str.EndsWith("EmbedCounties_Kansas.txt"));

            using Stream stream = assembly.GetManifestResourceStream(resourceName);
            using StreamReader reader = new StreamReader(stream);
            string result = reader.ReadToEnd();
            // now split it into a collecction
            result = result.Replace("\r\n", "|");

            LogProcessor.Kansas = (Lookup<string, string>)result.Split('|').Select(x => x.Split(',')).ToLookup(x => x[0], x => x[1]);
        }

        /// <summary>
        /// Load the list of Ohio counties.
        /// </summary>
        /// <param name="assembly">Assembly</param>
        private void LoadOhioCounties(Assembly assembly)
        {
            string resourceName = assembly.GetManifestResourceNames()
                            .Single(str => str.EndsWith("EmbedCounties_Ohio.txt"));

            using Stream stream = assembly.GetManifestResourceStream(resourceName);
            using StreamReader reader = new StreamReader(stream);
            string result = reader.ReadToEnd();
            result = result.Replace("\r\n", "|");

            LogProcessor.Ohio = (Lookup<string, string>)result.Split('|').Select(x => x.Split(',')).ToLookup(x => x[0], x => x[1]);
        }

        /// <summary>
        /// Use the .dat files initially to build the .txt files.
        /// The .dat files are too large to push to GitHub plus the smaller
        /// .txt files will load faster.
        /// Embed the .dat files and build the .txt files then remove the .dat
        /// and embed the .txt files.
        /// Only needed when a new ULS.dat is downloaded from the FCC.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BackgroundWorkerLoadULSResourceFiles_DoWork(object sender, DoWorkEventArgs e)
        {
            Dictionary<string, string> ULSStateData = new Dictionary<string, string>(900000);
            var assembly = Assembly.GetExecutingAssembly();
            string line;

            // only for initial file build
            string resourceName = assembly.GetManifestResourceNames()
             .Single(str => str.EndsWith("EmbedULS_HD.dat"));

            string[] ulsData = new string[50];
            Dictionary<string, string> ulsHD = new Dictionary<string, string>(900000);

            using (Stream stream = assembly.GetManifestResourceStream(resourceName))
            using (StreamReader reader = new StreamReader(stream))
            {
                while ((line = reader.ReadLine()) != null)
                {
                    ulsData = line.Split('|');
                    if (ulsData[5] == "A")
                    {
                        if (!ulsHD.ContainsKey(ulsData[4]))
                        {
                            ulsHD.Add(ulsData[4], ulsData[1]);
                        }
                    }
                }
            }

            List<string[]> temp = new List<string[]>(900000);

            resourceName = assembly.GetManifestResourceNames()
              .Single(str => str.EndsWith("EmbedULSCallData.dat"));

            using (Stream stream = assembly.GetManifestResourceStream(resourceName))
            using (StreamReader reader = new StreamReader(stream))
            {
                while ((line = reader.ReadLine()) != null)
                {
                    ulsData = line.Split('|');
                    temp.Add(ulsData);
                    if (ulsData[6] != "")
                    {
                        if (!ULSStateData.ContainsKey(ulsData[4]))
                        {
                            // if the USI matches the USI in the ulsHD dictionary then add it
                            if (!ULSStateData.ContainsKey(ulsData[4]) && ulsHD.ContainsKey(ulsData[4]))
                            {
                                if (ulsHD[ulsData[4]] == ulsData[1])
                                {
                                    ULSStateData.Add(ulsData[4], ulsData[17]);
                                }
                            }
                        }
                    }
                }
            }

            BuildDataFiles(ULSStateData, "EmbedULSCallData.txt");
            Console.WriteLine("ULS Resource files loaded.");
        }

        private void BuildDataFiles(Dictionary<string, string> ulsHD, string fileName)
        {
            Console.WriteLine("Building data files.");
            string line;
            using StreamWriter outputFile = new StreamWriter(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), fileName));
            ulsHD.ToList().ForEach(kv =>
            {
                line = kv.Key + "|" + kv.Value;
                outputFile.WriteLine(line);
            });
        }

        #endregion

        #region Select Log Folder and Detect Contest

        /// <summary>
        /// A folder (or a log file in it) was dropped on the drop zone.
        /// </summary>
        private void DropZoneFolder_FolderDropped(object sender, string folder)
        {
            OpenLogFolder(folder);
        }

        /// <summary>
        /// The drop zone was clicked: browse for a folder.
        /// </summary>
        private void DropZoneFolder_BrowseRequested(object sender, EventArgs e)
        {
            SelectLogFileSourceFolder();
        }

        /// <summary>
        /// Step 1. Browse for a log folder.
        /// </summary>
        private void ButtonLoadLogs_Click(object sender, EventArgs e)
        {
            SelectLogFileSourceFolder();
        }

        /// <summary>
        /// Load the same folder again, for example after a corrected log was copied into it.
        /// </summary>
        private void ButtonReloadLogs_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(LogSourceFolder))
            {
                SelectLogFileSourceFolder();
                return;
            }

            if (!Directory.Exists(LogSourceFolder))
            {
                MessageBox.Show("The folder " + LogSourceFolder + " no longer exists.", "Unable to reload the logs",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            OpenLogFolder(LogSourceFolder);
        }

        /// <summary>
        /// Launch the folder browser dialog to select the folder the logs reside in.
        /// </summary>
        private void SelectLogFileSourceFolder()
        {
            if (Busy)
            {
                return;
            }

            if (!string.IsNullOrEmpty(LogSourceFolder))
            {
                LogFolderBrowserDialog.SelectedPath = LogSourceFolder;
            }

            if (LogFolderBrowserDialog.ShowDialog(this) == DialogResult.OK && !string.IsNullOrEmpty(LogFolderBrowserDialog.SelectedPath))
            {
                OpenLogFolder(LogFolderBrowserDialog.SelectedPath);
            }
        }

        /// <summary>
        /// Read the logs in a folder, work out the contest, session and year,
        /// then load the logs that belong to that contest.
        /// </summary>
        /// <param name="folder"></param>
        private void OpenLogFolder(string folder)
        {
            if (Busy)
            {
                UpdateLabel("Wait for the current step to finish before loading another folder.");
                return;
            }

            ResetViewsAndControls();

            LogSourceFolder = folder;
            DropZoneFolder.HasFolder = true;
            LogProcessor.LogSourceFolder = folder;

            List<FileInfo> files;
            try
            {
                LogProcessor.BuildFileList(out IEnumerable<FileInfo> fileList);
                files = fileList.ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Unable to read the folder", MessageBoxButtons.OK, MessageBoxIcon.Error);
                UpdateDetails();
                UpdateWorkflow();
                return;
            }

            if (files.Count == 0)
            {
                Detection = null;
                UpdateDetails();
                UpdateWorkflow();
                ShowBanner("There are no .log files in " + folder + ". Choose the folder that holds the contest logs.");
                UpdateLabel("No logs found.");
                return;
            }

            UpdateLabel("Reading " + files.Count.ToString() + " logs");
            Cursor = Cursors.WaitCursor;
            try
            {
                Detection = ContestDetector.Detect(files);
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            ContestYear = Detection.Year;

            if (!Detection.CanLoad)
            {
                // the folder still loads, but analysis is blocked until the logs are corrected
                ListUndeterminedLogs();
                UpdateDetails();
                UpdateWorkflow();
                UpdateLabel("Logs read. The " + (Detection.ContestDetermined ? "session" : "contest") + " could not be determined.");
                return;
            }

            if (!EnsureOutputFolder())
            {
                ListLogsNotLoaded("Not loaded: choose where contest results are saved");
                UpdateDetails();
                UpdateWorkflow();
                UpdateLabel("Logs not loaded. Choose an output folder, then click Reload.");
                return;
            }

            ActiveContest = Detection.Contest;
            Session = Detection.Session;

            SetupContestProperties();

            // the bad call list and, for the HQP, the Hawaii call list, from the folder;
            // anything missing is asked for now
            LoadCallListsFromFolder(folder);

            if (!AskForMissingCallLists(folder))
            {
                ListLogsNotLoaded("Not loaded: the Hawaii call list is needed");
                UpdateDetails();
                UpdateWorkflow();
                UpdateLabel("Logs not loaded. The Hawaii call list is needed: put it in the log folder and click Reload, or use the Hawaii call list button in Tools.");
                return;
            }

            LoadLogFiles();
        }

        /// <summary>
        /// Make sure there is a saved output folder that still exists. The first time,
        /// or when the saved folder is gone, ask for one. False when the user cancels.
        /// </summary>
        private bool EnsureOutputFolder()
        {
            string folder = Properties.Settings.Default.OutputFolder;

            if (!string.IsNullOrEmpty(folder) && Directory.Exists(folder))
            {
                return true;
            }

            string message = string.IsNullOrEmpty(folder)
                ? "Choose where contest results are saved."
                : "The output folder " + folder + " no longer exists. Choose where contest results are saved.";

            return ChooseOutputFolder(message);
        }

        /// <summary>
        /// Ask for the output folder and save it. False when the user cancels.
        /// </summary>
        private bool ChooseOutputFolder(string description)
        {
            string current = Properties.Settings.Default.OutputFolder;

            using (FolderBrowserDialog dialog = new FolderBrowserDialog
            {
                Description = description + " A folder for each contest and year is made inside it.",
                ShowNewFolderButton = true,
                SelectedPath = !string.IsNullOrEmpty(current) && Directory.Exists(current)
                    ? current
                    : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK || string.IsNullOrEmpty(dialog.SelectedPath))
                {
                    return false;
                }

                Properties.Settings.Default.OutputFolder = dialog.SelectedPath;
                Properties.Settings.Default.Save();
                return true;
            }
        }

        /// <summary>
        /// Change the output folder. Loaded logs are loaded again so every result
        /// goes to the new folder.
        /// </summary>
        private void FactOutput_Click(object sender, EventArgs e)
        {
            if (Busy)
            {
                UpdateLabel("Wait for the current step to finish before changing the output folder.");
                return;
            }

            bool logsLoaded = WorkflowStage >= 1 && !string.IsNullOrEmpty(LogSourceFolder) && Directory.Exists(LogSourceFolder);

            if (logsLoaded && MessageBox.Show(this,
                    "Changing the output folder loads the logs again. Analysis and scoring will need to be run again. Continue?",
                    "Change output folder", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
            {
                return;
            }

            string previous = Properties.Settings.Default.OutputFolder;

            if (!ChooseOutputFolder("Choose where contest results are saved."))
            {
                return;
            }

            UpdateDetails();

            if (logsLoaded && !string.Equals(previous, Properties.Settings.Default.OutputFolder, StringComparison.OrdinalIgnoreCase))
            {
                OpenLogFolder(LogSourceFolder);
            }
        }

        /// <summary>
        /// Enable various controls.
        /// Create folder paths.
        /// </summary>
        private void SetupContestProperties()
        {
            string session = null;
            string contestName = null;

            contestName = ActiveContest.ToString();

            PrintManager = null;

            BaseFolder = Path.Combine(Properties.Settings.Default.OutputFolder, contestName + "_" + ContestYear.ToString());

            switch (ActiveContest)
            {
                case ContestName.CW_OPEN:
                    if (CWOpen == null)
                    {
                        CWOpen = new ScoreCWOpen();
                        CWOpen.OnProgressUpdate += CWOpen_OnProgressUpdate;
                    }
                    session = EnumHelper.GetDescription(Session);
                    BaseFolder = Path.Combine(BaseFolder, session);
                    break;
                case ContestName.HQP:
                    if (HQP == null)
                    {
                        HQP = new ScoreHQP();
                        HQP.OnProgressUpdate += HQP_OnProgressUpdate;
                    }
                    if (CallLookUp == null && (PrefixListTask == null || PrefixListTask.IsFaulted))
                    {
                        PrefixListTask = Task.Run(() => LoadPrefixList());
                    }
                    break;
                default:
                    break;
            }

            WorkingFolder = Path.Combine(BaseFolder, BaseWorkingFolder);
            InspectFolder = Path.Combine(BaseFolder, BaseInspectFolder);
            ReportFolder = Path.Combine(BaseFolder, BaseReportFolder);
            ReviewFolder = Path.Combine(BaseFolder, BaseReviewFolder);
            ScoreFolder = Path.Combine(BaseFolder, BaseScoreFolder);

            PrintManager = new PrintManager(ActiveContest, ContestYear);
            LogProcessor._PrintManager = PrintManager;
            LogProcessor.ActiveContest = ActiveContest;
            LogAnalyser.ActiveContest = ActiveContest;
        }

        /// <summary>
        /// The contest or session could not be determined. List every log with its CONTEST: value.
        /// </summary>
        private void ListUndeterminedLogs()
        {
            LogEntries.Clear();

            foreach (LogScan scan in Detection.Logs)
            {
                string message;

                if (scan.ContestHeader == null)
                {
                    message = "Missing CONTEST: header";
                }
                else if (scan.Contest == ContestName.Select)
                {
                    message = "Unknown contest: CONTEST: " + scan.ContestHeader;
                }
                else
                {
                    message = "Not loaded. CONTEST: " + scan.ContestHeader;
                }

                LogEntries.Add(new LogEntry
                {
                    File = scan.File,
                    Kind = LogEntryKind.NotLoaded,
                    Message = message,
                    Included = false,
                    HasWarning = scan.ContestHeader == null || scan.Contest == ContestName.Select
                });
            }

            PopulateLogList();
        }

        /// <summary>
        /// Nothing could be loaded. List every log with the reason.
        /// </summary>
        private void ListLogsNotLoaded(string message)
        {
            LogEntries.Clear();

            foreach (LogScan scan in Detection.Logs)
            {
                LogEntries.Add(new LogEntry { File = scan.File, Kind = LogEntryKind.NotLoaded, Message = message });
            }

            PopulateLogList();
        }

        #endregion

        #region Load Log Files

        /// <summary>
        /// Sort the logs into ones to load and ones with header problems, copy the
        /// ones to load to the working folder and load them on another thread.
        /// </summary>
        private void LoadLogFiles()
        {
            string contestName = ContestDetector.DescribeContest(ActiveContest);

            LogEntries.Clear();
            ContestLogs = new List<ContestLog>(500);
            LoadedLogs = new List<ContestLog>(500);

            foreach (LogScan scan in Detection.Logs)
            {
                LogEntry entry = new LogEntry { File = scan.File, Included = true };

                if (scan.ContestKey == null)
                {
                    entry.Kind = LogEntryKind.ImportProblem;
                    entry.Message = "Missing CONTEST: header";
                }
                else if (scan.ContestKey != Detection.ContestKey)
                {
                    entry.Kind = LogEntryKind.ImportProblem;
                    entry.Message = "Contest mismatch: CONTEST: " + scan.ContestHeader + " (folder is " + contestName + ")";
                }
                else
                {
                    entry.Kind = LogEntryKind.Pending;
                    entry.Message = "Loading";
                }

                LogEntries.Add(entry);
            }

            List<LogEntry> toLoad = LogEntries.Where(l => l.Kind == LogEntryKind.Pending).ToList();

            try
            {
                CreateFolders();
                CopyLogFilesToWorkingFolder(toLoad);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Unable to prepare the working folders", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            PrintManager.InspectionFolder = InspectFolder;
            PrintManager.WorkingFolder = WorkingFolder;
            PrintManager.ReportFolder = ReportFolder;
            PrintManager.ReviewFolder = ReviewFolder;
            PrintManager.ScoreFolder = ScoreFolder;

            LogProcessor.WorkingFolder = WorkingFolder;
            LogProcessor.InspectionFolder = InspectFolder;

            UpdateListViewAnalysis("", "", "", true);
            UpdateListViewScore(new ContestLog(), true);

            ProgressBarLoad.Value = 0;
            ProgressBarLoad.Maximum = Math.Max(1, toLoad.Count);
            ProgressBarLoad.Visible = true;
            UpdateLabel("Loading " + toLoad.Count.ToString() + " " + contestName + " logs");

            Busy = true;
            UpdateDetails();
            UpdateWorkflow();
            Cursor = Cursors.WaitCursor;

            BackgroundWorkerLoadLogs.RunWorkerAsync(toLoad);
        }

        /// <summary>
        /// Create all the folders necessary to run program.
        /// Always clean the old folders.
        /// </summary>
        private void CreateFolders()
        {
            foreach (string folder in new[] { WorkingFolder, InspectFolder, ReportFolder, ReviewFolder, ScoreFolder })
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, true);
                }

                Directory.CreateDirectory(folder);
            }
        }

        /// <summary>
        /// Copy the log files being loaded to the working folder so the originals are never changed.
        /// </summary>
        private void CopyLogFilesToWorkingFolder(List<LogEntry> entries)
        {
            foreach (LogEntry entry in entries)
            {
                File.Copy(entry.File.FullName, Path.Combine(WorkingFolder, entry.FileName), true);
            }
        }

        #endregion

        #region Background Worker Load Logs

        /// <summary>
        /// Start building the log objects.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BackgroundWorkerLoadLogs_DoWork(object sender, DoWorkEventArgs e)
        {
            List<LogEntry> entries = (List<LogEntry>)e.Argument;

            // cleanup for next run
            LogProcessor.CallDictionary = new Dictionary<string, List<ContestLog>>(2000);
            LogProcessor.NameDictionary = new Dictionary<string, List<Tuple<string, int>>>(2000);

            // the HQP prefix list is loaded on another thread and is needed now
            PrefixListTask?.Wait();

            foreach (LogEntry entry in entries.OrderBy(x => x.File.FullName.ToUpper()))
            {
                int countBefore = ContestLogs.Count;
                string failedFile = LogProcessor.BuildContestLog(entry.File, ContestLogs, Session);

                if (failedFile != null || ContestLogs.Count == countBefore)
                {
                    entry.Kind = LogEntryKind.AutoExcluded;
                    entry.Included = false;
                    entry.HasWarning = true;
                    entry.Message = "Excluded automatically: " + FailSummary(LogProcessor.FailReason) + ". Copy placed in Inspect";
                    continue;
                }

                entry.Log = ContestLogs[ContestLogs.Count - 1];
                entry.Kind = LogEntryKind.Loaded;
                entry.Included = true;

                List<string> notes = new List<string>();

                int outOfSession = entry.Log.OutOfSessionQSOs.Count;
                if (outOfSession > 0)
                {
                    notes.Add(outOfSession.ToString() + (outOfSession == 1 ? " QSO" : " QSOs")
                        + " outside " + EnumHelper.GetDescription(Session) + " get no credit");
                }

                // invalid header values first: they are shown in red
                notes.AddRange(entry.Log.HeaderProblems);

                if (entry.Log.SentNameMismatchQSOs.Count > 0)
                {
                    notes.Add(SentNameNote(entry.Log));
                }

                if (entry.Log.SentEntityMismatchQSOs.Count > 0)
                {
                    notes.Add(SentEntityNote(entry.Log));
                }

                notes.AddRange(entry.Log.HeaderNotes);

                if (entry.Log.NeedsReview)
                {
                    // the contest manager decides: exclude the log, or correct it and reload
                    notes[notes.Count - 1] += CopyLogToReviewFolder(entry);
                }

                entry.HasWarning = notes.Count > 0;
                entry.HasError = entry.Log.HeaderProblems.Count > 0;
                entry.Message = notes.Count == 0 ? "Loaded" : "Loaded. " + string.Join(". ", notes);
            }
        }

        /// <summary>
        /// The Log status note for a log whose sent name changes during the session.
        /// </summary>
        private static string SentNameNote(ContestLog contestLog)
        {
            List<QSO> mismatches = contestLog.SentNameMismatchQSOs;
            string otherNames = string.Join(", ", mismatches
                .Select(q => q.OperatorName)
                .Distinct(StringComparer.OrdinalIgnoreCase));

            return "Sent name not consistent: first QSO sent " + contestLog.SessionSentName + ", "
                + mismatches.Count.ToString() + (mismatches.Count == 1 ? " QSO sent " : " QSOs sent ") + otherNames;
        }

        /// <summary>
        /// The Log status note for an HQP log that sends more than one entity,
        /// for example a station that moved to another district and kept one log.
        /// </summary>
        private static string SentEntityNote(ContestLog contestLog)
        {
            List<QSO> mismatches = contestLog.SentEntityMismatchQSOs;
            string otherEntities = string.Join(", ", mismatches
                .Select(q => q.OperatorEntity)
                .Distinct(StringComparer.OrdinalIgnoreCase));

            return "Sends more than one location: most QSOs sent " + contestLog.SentEntity + ", "
                + mismatches.Count.ToString() + (mismatches.Count == 1 ? " QSO sent " : " QSOs sent ") + otherEntities;
        }

        /// <summary>
        /// Put a copy of a log that needs review in the Review folder, with a .txt
        /// file next to it listing the QSOs to look at. Returns the note for Log status.
        /// </summary>
        private string CopyLogToReviewFolder(LogEntry entry)
        {
            ContestLog contestLog = entry.Log;

            try
            {
                File.Copy(entry.File.FullName, Path.Combine(ReviewFolder, entry.FileName), true);

                List<string> lines = new List<string>
                {
                    entry.FileName + " needs review.",
                    ""
                };

                if (contestLog.HeaderProblems.Count > 0)
                {
                    lines.Add("Header lines with a value that is not valid:");
                    lines.AddRange(contestLog.HeaderProblems);
                    lines.Add("");
                }

                if (contestLog.SentNameMismatchQSOs.Count > 0)
                {
                    lines.Add("The name sent on the first QSO of the session must be sent on every QSO of the session.");
                    lines.Add("First QSO sent: " + contestLog.SessionSentName);
                    lines.Add("");
                    lines.Add(contestLog.SentNameMismatchQSOs.Count.ToString()
                        + (contestLog.SentNameMismatchQSOs.Count == 1 ? " QSO sent" : " QSOs sent") + " a different name:");
                    lines.AddRange(contestLog.SentNameMismatchQSOs.Select(q => q.RawQSO));
                    lines.Add("");
                }

                if (contestLog.SentEntityMismatchQSOs.Count > 0)
                {
                    lines.Add("A log covers one location: every QSO must send the same district, state, province or DX.");
                    lines.Add("A station that moved sends a separate log for each location.");
                    lines.Add("Most QSOs sent: " + contestLog.SentEntity);
                    lines.Add("");
                    lines.Add(contestLog.SentEntityMismatchQSOs.Count.ToString()
                        + (contestLog.SentEntityMismatchQSOs.Count == 1 ? " QSO sent" : " QSOs sent") + " something else:");
                    lines.AddRange(contestLog.SentEntityMismatchQSOs.Select(q => q.RawQSO));
                    lines.Add("");
                }

                lines.Add("Exclude the log on Log status, or correct it, copy it to " + LogSourceFolder + " and reload.");

                File.WriteAllLines(Path.Combine(ReviewFolder, entry.FileName + ".txt"), lines);

                return ". Copy placed in Review";
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return ". Copy to Review failed: " + ex.Message;
            }
        }

        /// <summary>
        /// The first useful line of a load failure, for the Log status list.
        /// </summary>
        private static string FailSummary(string failReason)
        {
            const string inspectNote = "Check the Inspect folder for details.";

            if (string.IsNullOrWhiteSpace(failReason))
            {
                return "the log could not be read";
            }

            string summary = failReason
                .Replace(inspectNote, "")
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(l => l.Trim().TrimStart('-').Trim())
                .FirstOrDefault(l => l.Length > 0);

            if (string.IsNullOrEmpty(summary))
            {
                return "the log could not be read";
            }

            summary = summary.TrimEnd('.');
            return char.ToLowerInvariant(summary[0]) + summary.Substring(1);
        }

        /// <summary>
        /// Update the progress bar.
        /// </summary>
        /// <param name="progress"></param>
        private void LogProcessor_OnProgressUpdate(int progress)
        {
            UpdateProgress(progress);
        }

        /// <summary>
        /// When the background worker has completed, list the logs and their status.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BackgroundWorkerLoadLogs_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            Busy = false;
            Cursor = Cursors.Default;
            ProgressBarLoad.Visible = false;

            LoadedLogs = ContestLogs.ToList();

            if (e.Error != null)
            {
                MessageBox.Show(e.Error.Message, "Unable to load the logs", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            foreach (LogEntry entry in LogEntries.Where(l => l.Kind == LogEntryKind.Pending))
            {
                entry.Kind = LogEntryKind.AutoExcluded;
                entry.Included = false;
                entry.HasWarning = true;
                entry.Message = "Excluded automatically: the log could not be read";
            }

            WorkflowStage = 1;
            PopulateLogList();

            EnableControl(ButtonPreScoreReports, true);
            EnableControl(buttonLogSearch, true);

            UpdateDetails();
            UpdateWorkflow();

            UpdateLabel(BlockReason() == null
                ? LoadedLogs.Count.ToString() + " logs loaded. Ready to analyze."
                : "Logs loaded. Fix the problems on Log status before analysis.");
        }

        #endregion

        #region Log Status List and Include

        /// <summary>
        /// Fill the Log status list from LogEntries.
        /// </summary>
        private void PopulateLogList()
        {
            PopulatingLogList = true;
            ListViewLoad.BeginUpdate();

            try
            {
                ListViewLoad.Items.Clear();

                foreach (LogEntry entry in LogEntries.OrderBy(l => l.FileName, StringComparer.OrdinalIgnoreCase))
                {
                    ListViewItem item = new ListViewItem("")
                    {
                        Tag = entry,
                        Checked = entry.Included,
                        UseItemStyleForSubItems = true
                    };
                    item.SubItems.Add(entry.FileName);
                    item.SubItems.Add("");
                    StyleLogItem(item);
                    ListViewLoad.Items.Add(item);
                }
            }
            finally
            {
                ListViewLoad.EndUpdate();
                PopulatingLogList = false;
            }

            LabelEmpty.Visible = ListViewLoad.Items.Count == 0;
            TabControlMain.SelectTab(TabPageLogStatus);
        }

        /// <summary>
        /// Colour a Log status row and set its message.
        /// </summary>
        private void StyleLogItem(ListViewItem item)
        {
            LogEntry entry = (LogEntry)item.Tag;
            string message = entry.Message;
            Color fore = Theme.Text;
            Color back = Color.White;

            switch (entry.Kind)
            {
                case LogEntryKind.ImportProblem:
                    fore = Theme.Error;
                    break;
                case LogEntryKind.AutoExcluded:
                    fore = Theme.Warning;
                    break;
                case LogEntryKind.NotLoaded:
                    fore = entry.HasWarning ? Theme.Error : Theme.TextSecondary;
                    break;
                default:
                    fore = entry.HasError ? Theme.Error : entry.HasWarning ? Theme.Warning : Theme.Text;
                    break;
            }

            if (entry.CanToggle && !entry.Included)
            {
                message += " (excluded by you)";
                fore = Theme.TextSecondary;
                back = Theme.ExcludedRowBack;
            }

            item.SubItems[2].Text = message;
            item.ForeColor = fore;
            item.BackColor = back;
            item.ToolTipText = entry.FileName + ": " + message;
        }

        /// <summary>
        /// Only logs that loaded or that have header problems can be included or
        /// excluded, and only until analysis starts.
        /// </summary>
        private void ListViewLoad_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (PopulatingLogList)
            {
                return;
            }

            LogEntry entry = ListViewLoad.Items[e.Index].Tag as LogEntry;

            if (entry == null || !entry.CanToggle)
            {
                e.NewValue = e.CurrentValue;
                return;
            }

            if (Busy || AnalysisStarted)
            {
                e.NewValue = e.CurrentValue;
                UpdateLabel("Reload the folder to change which logs are included.");
            }
        }

        /// <summary>
        /// The user included or excluded a log.
        /// Unchecking a log does not change the detected contest or session.
        /// </summary>
        private void ListViewLoad_ItemChecked(object sender, ItemCheckedEventArgs e)
        {
            if (PopulatingLogList || !(e.Item.Tag is LogEntry entry))
            {
                return;
            }

            bool wasBlocked = BlockReason() != null;

            entry.Included = e.Item.Checked;
            StyleLogItem(e.Item);

            UpdateDetails();
            UpdateWorkflow();

            bool isBlocked = BlockReason() != null;
            if (wasBlocked && !isBlocked)
            {
                UpdateLabel("Ready to analyze.");
            }
            else if (!wasBlocked && isBlocked)
            {
                UpdateLabel("Fix the problems on Log status before analysis.");
            }
        }

        /// <summary>
        /// The loaded logs the user left included, in load order.
        /// </summary>
        private List<ContestLog> IncludedLogs()
        {
            HashSet<ContestLog> excluded = new HashSet<ContestLog>(LogEntries
                .Where(l => l.Kind == LogEntryKind.Loaded && !l.Included)
                .Select(l => l.Log));

            return LoadedLogs.Where(l => !excluded.Contains(l)).ToList();
        }

        #endregion

        #region Contest Details, Banner and Workflow

        /// <summary>
        /// Why analysis can't start, or null when it can.
        /// </summary>
        private string BlockReason()
        {
            if (Detection == null)
            {
                return null;
            }

            if (!Detection.ContestDetermined)
            {
                if (Detection.MajorityKey != null)
                {
                    return "Most logs are for " + Detection.MajorityKey + ", which this app doesn’t score. Choose a CW Open or Hawaii QSO Party folder.";
                }

                return "No contest has more than half of the logs’ CONTEST: votes. Unchecking logs does not change this: correct the CONTEST: lines and reload.";
            }

            if (!Detection.SessionDetermined)
            {
                return "No CW Open session has more than half of the QSOs that fall in a session window. Correct the logs and reload.";
            }

            if (WorkflowStage < 1)
            {
                return null;
            }

            if (LogEntries.Any(l => l.Kind == LogEntryKind.ImportProblem && l.Included))
            {
                return "Correct the logs marked in red and reload, or uncheck Include on Log status to leave them out.";
            }

            int needReview = LogEntries.Count(l => l.Kind == LogEntryKind.Loaded && l.Included && l.Log != null && l.Log.NeedsReview);
            if (needReview > 0)
            {
                return needReview.ToString() + (needReview == 1 ? " log needs" : " logs need")
                    + " review: see the notes on Log status. Uncheck Include to leave "
                    + (needReview == 1 ? "it" : "them") + " out, or correct the log from the Review folder, copy it to the log folder and reload.";
            }

            if (!IncludedLogs().Any())
            {
                return "No logs are included. Check Include for at least one loaded log.";
            }

            return null;
        }

        /// <summary>
        /// Draw the thin border around the Contest details card.
        /// </summary>
        private void CardBorder_Paint(object sender, PaintEventArgs e)
        {
            Control card = (Control)sender;
            using (Pen pen = new Pen(Theme.CardBorder))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            }
        }

        private void ShowBanner(string text)
        {
            BannerBlocked.Text = text;
            BannerBlocked.Visible = !string.IsNullOrEmpty(text);
        }

        /// <summary>
        /// Fill in the Contest details panel and the blocking banner.
        /// </summary>
        private void UpdateDetails()
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(UpdateDetails));
                return;
            }

            if (string.IsNullOrEmpty(LogSourceFolder))
            {
                FactFolder.Set("Not selected", FactStyle.NotSet);
            }
            else
            {
                FactFolder.Set(LogSourceFolder, FactStyle.Normal);
                ToolTipMain.SetToolTip(FactFolder, LogSourceFolder);
            }

            string outputFolder = Properties.Settings.Default.OutputFolder;
            if (string.IsNullOrEmpty(outputFolder))
            {
                FactOutput.Set("Asked for on first load", FactStyle.NotSet);
                ToolTipMain.SetToolTip(FactOutput, "Click to choose where contest results are saved");
            }
            else
            {
                FactOutput.Set(outputFolder, Directory.Exists(outputFolder) ? FactStyle.Normal : FactStyle.Warning);
                ToolTipMain.SetToolTip(FactOutput, (BaseFolder ?? outputFolder) + Environment.NewLine + "Click to change where contest results are saved");
            }

            if (Detection == null)
            {
                FactContest.Set("Not determined", FactStyle.NotSet);
                FactSession.Set("Not determined", FactStyle.NotSet);
                FactYear.Set("Not determined", FactStyle.NotSet);
                FactLogs.Set("—", FactStyle.NotSet);
                FactQsos.Set("—", FactStyle.NotSet);
                FactStatus.Set("Not loaded", FactStyle.NotSet);
                LabelDetailsSubtitle.Visible = false;
                LabelRule.Text = "";
                LabelRule.Visible = false;
                if (string.IsNullOrEmpty(LogSourceFolder))
                {
                    ShowBanner(null);
                }
                return;
            }

            LabelDetailsSubtitle.Visible = true;

            // contest
            if (Detection.ContestDetermined)
            {
                FactContest.Set(ContestDetector.DescribeContest(Detection.Contest), FactStyle.Normal);
            }
            else if (Detection.MajorityKey != null)
            {
                FactContest.Set("Not supported: " + Detection.MajorityKey, FactStyle.Warning);
            }
            else
            {
                FactContest.Set("No majority", FactStyle.Warning);
            }

            // session
            if (!Detection.ContestDetermined)
            {
                FactSession.Set("Not determined", FactStyle.Warning);
            }
            else if (Detection.Contest != ContestName.CW_OPEN)
            {
                FactSession.Set("None", FactStyle.Normal);
            }
            else if (Detection.SessionDetermined)
            {
                FactSession.Set(ContestDetector.DescribeSession(Detection.Session), FactStyle.Normal);
            }
            else
            {
                FactSession.Set("No majority", FactStyle.Warning);
            }

            FactYear.Set(Detection.Year.ToString(), FactStyle.Normal);

            // counts
            if (WorkflowStage >= 1)
            {
                List<ContestLog> included = IncludedLogs();
                FactLogs.Set(included.Count.ToString() + " of " + LogEntries.Count.ToString() + " included", FactStyle.Normal);
                FactQsos.Set(included.Sum(l => l.QSOCollection.Count).ToString("N0"), FactStyle.Normal);
            }
            else
            {
                FactLogs.Set(Detection.Logs.Count.ToString() + " in folder", FactStyle.Normal);
                FactQsos.Set(Detection.Logs.Sum(l => l.QsoTimes.Count).ToString("N0"), FactStyle.Normal);
            }

            // status and banner
            string blockReason = BlockReason();

            if (Busy)
            {
                FactStatus.Set("Working…", FactStyle.Normal);
            }
            else if (!Detection.ContestDetermined)
            {
                FactStatus.Set("Contest not determined", FactStyle.Warning);
            }
            else if (!Detection.SessionDetermined)
            {
                FactStatus.Set("Session not determined", FactStyle.Warning);
            }
            else if (blockReason != null)
            {
                int toFix = LogEntries.Count(l => l.Kind == LogEntryKind.ImportProblem && l.Included);
                FactStatus.Set(toFix > 0 ? toFix.ToString() + (toFix == 1 ? " log to fix" : " logs to fix") : "Can’t analyze yet", FactStyle.Warning);
            }
            else
            {
                switch (WorkflowStage)
                {
                    case 0:
                        FactStatus.Set("Not loaded", FactStyle.NotSet);
                        break;
                    case 1:
                        FactStatus.Set("Ready to analyze", FactStyle.Normal);
                        break;
                    case 2:
                        FactStatus.Set("Ready to score", FactStyle.Normal);
                        break;
                    default:
                        FactStatus.Set("Scored", FactStyle.Normal);
                        break;
                }
            }

            ShowBanner(Busy ? null : blockReason);

            LabelRule.Text = RuleText();
            LabelRule.Visible = LabelRule.Text.Length > 0;
        }

        /// <summary>
        /// The line under the details that explains how the contest or session was chosen.
        /// </summary>
        private string RuleText()
        {
            if (!Detection.ContestDetermined)
            {
                string votes = string.Join(", ", Detection.ContestVotes
                    .OrderByDescending(v => v.Value)
                    .Select(v => (v.Key == ContestName.CW_OPEN.ToString() ? "CW Open" : v.Key == ContestName.HQP.ToString() ? "Hawaii QSO Party" : v.Key) + " " + v.Value.ToString()));
                int missing = Detection.Logs.Count(l => l.ContestKey == null);

                return "CONTEST: votes: " + (votes.Length > 0 ? votes : "none")
                    + (missing > 0 ? "; " + missing.ToString() + " with no CONTEST: line" : "")
                    + ". A contest needs more than half of the votes.";
            }

            if (Detection.Contest == ContestName.CW_OPEN)
            {
                string counts = "Session 1 " + Detection.SessionVotes[Session.Session_1].ToString("N0")
                    + ", Session 2 " + Detection.SessionVotes[Session.Session_2].ToString("N0")
                    + ", Session 3 " + Detection.SessionVotes[Session.Session_3].ToString("N0");

                return "CW Open: the session is the one window holding more than half of the QSOs (" + counts
                    + "). QSOs outside it get no credit; a log with none inside it is excluded.";
            }

            return "Hawaii QSO Party: the whole contest period is scored; there are no sessions.";
        }

        /// <summary>
        /// Set the state of the three workflow steps.
        /// </summary>
        private void UpdateWorkflow()
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(UpdateWorkflow));
                return;
            }

            bool blocked = BlockReason() != null;
            bool hasFolder = !string.IsNullOrEmpty(LogSourceFolder);

            if (Busy)
            {
                ButtonLoadLogs.State = StepState.Locked;
            }
            else
            {
                ButtonLoadLogs.State = hasFolder ? StepState.Done : StepState.Current;
            }
            ButtonLoadLogs.Subtitle = hasFolder ? "Choose another folder" : "Drop or browse for a folder";
            ButtonReloadLogs.Enabled = hasFolder && !Busy;

            if (Busy || blocked || WorkflowStage < 1)
            {
                ButtonStartAnalysis.State = StepState.Locked;
            }
            else
            {
                ButtonStartAnalysis.State = WorkflowStage == 1 ? StepState.Current : StepState.Done;
            }
            ButtonStartAnalysis.Subtitle = blocked && Detection != null ? "Blocked: see the message above" : "Match QSOs across all logs";

            if (Busy || blocked || WorkflowStage < 2)
            {
                ButtonScoreLogs.State = StepState.Locked;
            }
            else
            {
                ButtonScoreLogs.State = WorkflowStage == 2 ? StepState.Current : StepState.Done;
            }

            ButtonLoadHawaiiCalls.Visible = ActiveContest == ContestName.HQP && Detection != null && Detection.Contest == ContestName.HQP;
            DropZoneFolder.Enabled = !Busy;
        }

        #endregion

        #region Start Log Analysis

        /// <summary>
        /// Open first log
        /// get first QSO
        /// get Contact call sign
        /// see if it is in any other logs
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void ButtonStartAnalysis_Click(object sender, EventArgs e)
        {
            if (Busy || BlockReason() != null)
            {
                return;
            }

            // only the included logs are checked and scored; the QSOs of excluded
            // logs must not be used to check other logs
            if (!AnalysisStarted)
            {
                ContestLogs = IncludedLogs();

                if (ContestLogs.Count != LoadedLogs.Count)
                {
                    LogProcessor.RebuildDictionaries(ContestLogs);
                }

                AnalysisStarted = true;
            }

            TabControlMain.SelectTab(TabPageAnalysis);
            AnalyzeLogs();
        }

        /// <summary>
        /// Clear the ListView and Reset the progress bar.
        /// </summary>
        private void AnalyzeLogs()
        {
            UpdateListViewAnalysis("", "", "", true);
            ShowCallListsInAnalysis();
            ResetProgressBar(true);
            ProgressBarLoad.Visible = true;

            Busy = true;
            UpdateDetails();
            UpdateWorkflow();
            Cursor = Cursors.WaitCursor;

            BackgroundWorkerAnalyzeLogs.RunWorkerAsync();
        }

        #endregion

        #region BackGround Worker Analyze Logs

        /// <summary>
        ///
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BackgroundWorkerAnalyzeLogs_DoWork(object sender, DoWorkEventArgs e)
        {
            UpdateLabel("");

            ContestLogs = ContestLogs.OrderBy(x => x.LogOwner).ToList();

            LogAnalyser.ActiveContest = ActiveContest;
            LogAnalyser.PreAnalyzeContestLogs(ContestLogs, LogProcessor.CallDictionary, LogProcessor.NameDictionary);

            UpdateListViewAnalysis("Analysis completed", "----------", "----------", false);
            ResetProgressBar(true);
        }

        /// <summary>
        /// Update the list view with the call sign last processed.
        /// </summary>
        /// <param name="value"></param>
        private void LogAnalyser_OnProgressUpdate(string value, string qsoCount, string validQsoCount, int progress)
        {

            if (value.Length > 1)
            {
                UpdateListViewAnalysis(value, qsoCount, validQsoCount, false);
                UpdateProgress(progress);
            }
            else
            {
                if (value == "1")
                {
                    UpdateLabel("Analysing Contest Logs");
                }

                if (value == "2")
                {
                    UpdateLabel("Analysing Pass 2");
                }
            }
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BackgroundWorkerAnalyzeLogs_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            Busy = false;
            Cursor = Cursors.Default;
            ProgressBarLoad.Visible = false;

            if (e.Error != null)
            {
                UpdateListViewAnalysis(e.Error.Message, "Error", "Error", false);
                UpdateLabel("Log analysis failed");
            }
            else
            {
                UpdateListViewAnalysis("-----------------------", "", "", false);
                UpdateListViewAnalysis("Log analysis completed!", "", "", false);
                WorkflowStage = Math.Max(WorkflowStage, 2);
                UpdateLabel("Log analysis completed");
            }

            ResetProgressBar(true);
            UpdateDetails();
            UpdateWorkflow();
        }

        #endregion

        #region Score Logs

        /// <summary>
        ///
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void ButtonScoreLogs_Click(object sender, EventArgs e)
        {
            if (Busy)
            {
                return;
            }

            TabControlMain.SelectTab(TabPageScoring);
            UpdateListViewScore(new ContestLog(), true);

            UpdateLabel("Scoring Contest Logs");

            Busy = true;
            UpdateDetails();
            UpdateWorkflow();
            Cursor = Cursors.WaitCursor;
            ResetProgressBar(true);
            ProgressBarLoad.Visible = true;
            // now score each log
            BackgroundWorkerScoreLogs.RunWorkerAsync();
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BackgroundWorkerScoreLogs_DoWork(object sender, DoWorkEventArgs e)
        {
            switch (ActiveContest)
            {
                case ContestName.CW_OPEN:
                    CWOpen.ScoreContestLogs(ContestLogs);
                    break;
                case ContestName.HQP:
                    HQP.ScoreContestLogs(ContestLogs);
                    break;
            }

            // Write the reports here too, so the window stays responsive while they are written.
            UpdateListViewAnalysis("-----------------------", "", "", false);
            UpdateListViewScore("Log scoring complete.", false);
            UpdateLabel("Writing the score reports");

            PrintQSORejectReport();
            UpdateListViewAnalysis("-----------------------", "", "", false);
            UpdateListViewScore("Rejected QSO report has been generated.", false);

            PrintQSOReviewReport();
            UpdateListViewAnalysis("-----------------------", "", "", false);
            UpdateListViewScore("Review QSO report has been generated.", false);

            PrintFinalScoreReport();
            UpdateListViewAnalysis("-----------------------", "", "", false);
            UpdateListViewScore("Final score report has been generated.", false);
        }

        private void CWOpen_OnProgressUpdate(ContestLog contestLog, int progress)
        {
            UpdateProgress(progress);
            UpdateListViewScore(contestLog, false);
        }

        private void HQP_OnProgressUpdate(ContestLog contestLog, int progress)
        {
            UpdateProgress(progress);
            UpdateListViewScore(contestLog, false);
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BackgroundWorkerScoreLogs_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            Busy = false;
            ProgressBarLoad.Visible = false;

            if (e.Error != null)
            {
                UpdateListViewScore(e.Error.Message, false);
                UpdateLabel("Log scoring failed");
            }
            else
            {
                WorkflowStage = 3;
                UpdateLabel("Log scoring completed. Reports are in " + BaseFolder);
            }

            ResetProgressBar(true);
            UpdateDetails();
            UpdateWorkflow();

            Cursor = Cursors.Default;
        }

        #endregion

        #region Update Labels and ListViews

        /// <summary>
        /// Show a message in the status bar. Prevent cross thread calls.
        /// </summary>
        /// <param name="message"></param>
        private void UpdateLabel(string message)
        {
            if (InvokeRequired)
            {
                this.BeginInvoke(new Action<string>(this.UpdateLabel), message);
                return;
            }

            LabelProgress.Text = message;
        }

        /// <summary>
        /// Clear everything when a new folder is loaded.
        /// </summary>
        private void ResetViewsAndControls()
        {
            LogSourceFolder = null;
            Detection = null;
            WorkflowStage = 0;
            AnalysisStarted = false;

            LogEntries.Clear();
            ContestLogs = new List<ContestLog>();
            LoadedLogs = new List<ContestLog>();

            ProgressBarLoad.Visible = false;
            ShowBanner(null);

            ListViewLoad.Items.Clear();
            ListViewAnalysis.Items.Clear();
            ListViewScore.Items.Clear();
            ListViewCompare.Items.Clear();
            ListViewLogSearch.Items.Clear();
            LabelEmpty.Visible = true;

            EnableControl(ButtonPreScoreReports, false);
            EnableControl(buttonLogSearch, false);

            TabControlMain.SelectTab(TabPageLogStatus);
        }

        /// <summary>
        /// Prevent cross thread calls.
        /// </summary>
        /// <param name="message"></param>
        /// <param name="clear"></param>
        private void UpdateListViewAnalysis(string message, string count, string validCount, bool clear)
        {
            if (InvokeRequired)
            {
                this.BeginInvoke(new Action<string, string, string, bool>(this.UpdateListViewAnalysis), message, count, validCount, clear);
                return;
            }

            if (clear)
            {
                ListViewAnalysis.Items.Clear();
            }
            else
            {
                ListViewItem item = new ListViewItem(message);
                item.SubItems.Add(count);
                item.SubItems.Add(validCount);
                ListViewAnalysis.Items.Insert(0, item);
            }
        }

        /// <summary>
        /// Prevent cross thread calls.
        /// </summary>
        /// <param name="logOwner"></param>
        /// <param name="clear"></param>
        private void UpdateListViewScore(ContestLog contestLog, bool clear)
        {
            int validQsoCount = 0;

            if (InvokeRequired)
            {
                BeginInvoke(new Action<ContestLog, bool>(this.UpdateListViewScore), contestLog, clear);
                return;
            }

            if (clear)
            {
                ListViewScore.Items.Clear();
            }
            else
            {
                validQsoCount = contestLog.QSOCollection.Where(q => q.Status == QSOStatus.ValidQSO || q.Status == QSOStatus.ReviewQSO).ToList().Count();

                ListViewItem item = new ListViewItem(contestLog.LogOwner + "     -     " + contestLog.LogHeader.PrimaryName);
                item.SubItems.Add(contestLog.Operator);
                item.SubItems.Add(contestLog.Station);
                item.SubItems.Add(contestLog.QSOCollection.Count.ToString());
                item.SubItems.Add(validQsoCount.ToString());
                switch (ActiveContest)
                {
                    case ContestName.CW_OPEN:
                        item.SubItems.Add(contestLog.CWOpenTotalMultipliers.ToString());
                        break;
                    case ContestName.HQP:
                        item.SubItems.Add(contestLog.HQPTotalMultipliers.ToString());
                        break;
                }
                item.SubItems.Add(contestLog.ClaimedScore.ToString());
                item.SubItems.Add(contestLog.ActualScore.ToString());
                ListViewScore.Items.Insert(0, item);
            }
        }

        /// <summary>
        /// Prevent cross thread calls.
        /// </summary>
        /// <param name="message"></param>
        /// <param name="clear"></param>
        private void UpdateListViewScore(string message, bool clear)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string, bool>(this.UpdateListViewScore), message, clear);
                return;
            }

            if (clear)
            {
                ListViewScore.Items.Clear();
            }
            else
            {
                ListViewItem item = new ListViewItem(message);
                _ = ListViewScore.Items.Insert(0, item);
            }
        }

        /// <summary>
        ///  Of course it would not necessarily have ALL QSOs the guy made,
        ///  but probably most of them. From that I can see trends for band, mode, etc.
        /// </summary>
        /// <param name="contestLog"></param>
        /// <param name="clear"></param>
        private void UpdateListViewLogSearch(QSO qso, bool clear)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<QSO, bool>(this.UpdateListViewLogSearch), qso, clear);
                return;
            }

            if (clear)
            {
                ListViewLogSearch.Items.Clear();
            }
            else
            {
                ListViewItem item = new ListViewItem(qso.OperatorCall);
                item.SubItems.Add(qso.ContactCall);
                item.SubItems.Add(qso.Band.ToString());
                item.SubItems.Add(EnumHelper.GetDescription(qso.Mode));
                item.SubItems.Add(qso.QSODateTime.ToString());
                item.SubItems.Add(qso.RawQSO);
                ListViewLogSearch.Items.Insert(0, item);
            }
        }


        /// <summary>
        /// Increment the progress bar. Prevent cross thread calls.
        /// </summary>
        /// <param name="count"></param>
        private void UpdateProgress(int count)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<int>(this.UpdateProgress), count);
                return;
            }

            // hack to get smooth progress bar
            if (ProgressBarLoad.Maximum >= ProgressBarLoad.Value + 2)
            {
                ProgressBarLoad.Value += 2;
                ProgressBarLoad.Value -= 1;
            }
            else
            {
                ProgressBarLoad.PerformStep();
            }
        }

        /// <summary>
        /// General method for preventing cross thread calls.
        /// </summary>
        private void EnableControl(Control control, bool clear)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<Control, bool>(this.EnableControl), control, clear);
                return;
            }

            control.Enabled = clear;
        }

        /// <summary>
        /// Prevent cross thread calls.
        /// </summary>
        /// <param name="clear"></param>
        private void ResetProgressBar(bool clear)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<bool>(this.ResetProgressBar), clear);
                return;
            }

            ProgressBarLoad.Value = 0;
            ProgressBarLoad.Maximum = 0;
            ProgressBarLoad.Maximum = ContestLogs?.Count ?? 0;
            Application.DoEvents();
        }

        #endregion

        #region ListView Click Handling

        private void ListViewScore_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            // pop up form with all of the statistics on it
            // only allow one form to show at a time

        }

        private void ListViewAnalysis_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            // popup form with all of the log entries
            // mark ones to review in blue
            // allow changes to be made and saved
            // allow multiple forms so thay can be compared
        }

        #endregion

        #region Show QSO Form

        /// <summary>
        ///
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void ListViewScore_DoubleClick(object sender, EventArgs e)
        {
            List<ContestLog> logList = new List<ContestLog>();
            string callsign = null;

            if (ListViewScore.SelectedItems.Count > 0)
            {
                callsign = ListViewScore.SelectedItems[0].Text;
                logList = ContestLogs.Where(a => a.LogOwner == callsign).ToList();

                QSOForm form = new QSOForm(logList);
                form.Show();
            }
        }

        #endregion

        #region Print and Score Buttons

        /// <summary>
        /// Print a report for each log showing the QSOs that were not counted and why.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void ButtonPrint_Click(object sender, EventArgs e)
        {
            PrintQSORejectReport();
        }

        /// <summary>
        /// Show a report error on the UI thread. The reports are written by the
        /// scoring background worker, so this may be called from that thread.
        /// </summary>
        /// <param name="message"></param>
        private void ShowReportError(string message)
        {
            if (InvokeRequired)
            {
                // wait for the user to close it, as before
                Invoke(new Action<string>(ShowReportError), message);
                return;
            }

            MessageBox.Show(this, message);
        }

        /// <summary>
        ///
        /// </summary>
        private void PrintQSORejectReport()
        {
            try
            {
                PrintManager.PrintLogSummaryReports(ContestLogs);
            }
            catch (Exception ex)
            {
                // later just return a message to show in listview
                ShowReportError(ex.Message);
            }
        }

        /// <summary>
        ///
        /// </summary>
        private void PrintQSOReviewReport()
        {
            try
            {
                PrintManager.PrintReviewReport(ContestLogs);
            }
            catch (Exception ex)
            {
                // later just return a message to show in listview
                ShowReportError(ex.Message);
            }
        }

        /// <summary>
        /// Print the final score report for the CWOpen and HQP contest.
        /// </summary>
        private void PrintFinalScoreReport()
        {
            PDFGenerator pdfGenerator = new PDFGenerator(ActiveContest, ContestYear)
            {
                ScoreFolder = ScoreFolder
            };

            try
            {
                switch (ActiveContest)
                {
                    case ContestName.CW_OPEN:
                        PrintManager.PrintCWOpenCsvFile(ContestLogs);
                        pdfGenerator.PrintCWOpenPdfScoreSheet(ContestLogs);
                        break;
                    case ContestName.HQP:
                        PrintManager.PrintHQPCSVFileEx(ContestLogs);
                        pdfGenerator.PrintHQPPdfScoreSheet(ContestLogs);
                        break;
                }
            }
            catch (Exception ex)
            {
                ShowReportError(ex.Message);
            }
        }

        #endregion

        #region Bad Call List and Hawaii Call List

        // The call lists in use and where they came from. A list is found in the log
        // folder when the folder is opened; a list chosen by hand belongs to the folder
        // it was chosen for and is kept when that folder reloads.
        private ILookup<string, string> BadCallList = null;
        private string BadCallListFile = null;
        private string BadCallListChosenFor = null;
        // the folder where the user chose to analyze without a bad call list
        private string BadCallListDeclinedFor = null;
        private string HawaiiCallListFile = null;
        private string HawaiiCallListChosenFor = null;

        /// <summary>
        /// The two kinds of call list a log folder can hold.
        /// </summary>
        internal enum CallListKind
        {
            BadCalls,
            HawaiiCalls
        }

        /// <summary>
        /// Find a call list among the .csv files in the log folder, by name: a bad call
        /// list has "bad" in its name (2026BadGood.csv), a Hawaii call list has "hicall"
        /// or "hawaii" (2026_HiCalls.csv), ignoring case, digits and punctuation. If more
        /// than one file matches, the one with the contest year in its name is used.
        /// </summary>
        /// <returns>The file, or null if there is none or it isn't clear which one.</returns>
        internal static string FindCallListFile(string folder, CallListKind kind, int year)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            {
                return null;
            }

            List<string> matches = Directory.GetFiles(folder, "*.csv")
                .Where(file => IsCallListName(Path.GetFileNameWithoutExtension(file), kind))
                .OrderBy(file => file, StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (matches.Count > 1)
            {
                matches = matches.Where(file => Path.GetFileName(file).Contains(year.ToString())).ToList();
            }

            return matches.Count == 1 ? matches[0] : null;
        }

        private static bool IsCallListName(string name, CallListKind kind)
        {
            string letters = new string(name.Where(char.IsLetter).ToArray()).ToUpperInvariant();

            switch (kind)
            {
                case CallListKind.BadCalls:
                    return letters.Contains("BAD");
                case CallListKind.HawaiiCalls:
                    return letters.Contains("HICALL") || letters.Contains("HAWAII");
                default:
                    return false;
            }
        }

        /// <summary>
        /// Load the call lists found in the log folder. A list chosen by hand for this
        /// folder is kept; anything else is read again, so a changed file is picked up
        /// and a list from another folder is not used. The Hawaii call list is only
        /// for the HQP.
        /// </summary>
        private void LoadCallListsFromFolder(string folder)
        {
            List<string> notes = new List<string>();

            if (!SameFolder(BadCallListChosenFor, folder))
            {
                SetBadCallList(null, null, null);
                string file = FindCallListFile(folder, CallListKind.BadCalls, ContestYear);

                if (file != null)
                {
                    notes.Add(LoadBadCallList(file, null));
                }
            }

            if (ActiveContest != ContestName.HQP)
            {
                return;
            }

            if (!SameFolder(HawaiiCallListChosenFor, folder))
            {
                SetHawaiiCallList(null, null, null);
                string file = FindCallListFile(folder, CallListKind.HawaiiCalls, ContestYear);

                if (file != null)
                {
                    notes.Add(LoadHawaiiCallList(file, null));
                }
            }

            if (notes.Count > 0)
            {
                UpdateLabel(string.Join(" ", notes.Where(n => n != null)));
            }
        }

        private static bool SameFolder(string a, string b)
        {
            return a != null && b != null && string.Equals(Path.GetFullPath(a).TrimEnd('\\'), Path.GetFullPath(b).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
        }

        private void SetBadCallList(ILookup<string, string> list, string file, string chosenFor)
        {
            BadCallList = list;
            BadCallListFile = file;
            BadCallListChosenFor = chosenFor;
            LogAnalyser.BadCallList = list;
        }

        private void SetHawaiiCallList(ILookup<string, string> list, string file, string chosenFor)
        {
            LogProcessor.HawaiiCallList = list;
            HawaiiCallListFile = file;
            HawaiiCallListChosenFor = chosenFor;
        }

        /// <summary>
        /// Read a bad call list file and use it.
        /// </summary>
        /// <param name="file"></param>
        /// <param name="chosenFor">the folder it was chosen for by hand, or null if it was found in the folder</param>
        /// <returns>A status message.</returns>
        private string LoadBadCallList(string file, string chosenFor)
        {
            try
            {
                ILookup<string, string> list = ReadCallPairFile(file, out int skipped);
                SetBadCallList(list, file, chosenFor);
                return "Loaded bad call list " + Path.GetFileName(file) + ": " + list.Count.ToString() + " entries." + SkippedLinesNote(skipped);
            }
            catch (Exception ex)
            {
                return "Unable to load bad call list " + Path.GetFileName(file) + ". " + ex.Message;
            }
        }

        /// <summary>
        /// Read a Hawaii call list file and use it.
        /// </summary>
        /// <param name="file"></param>
        /// <param name="chosenFor">the folder it was chosen for by hand, or null if it was found in the folder</param>
        /// <returns>A status message.</returns>
        private string LoadHawaiiCallList(string file, string chosenFor)
        {
            try
            {
                ILookup<string, string> list = ReadCallPairFile(file, out int skipped);
                SetHawaiiCallList(list, file, chosenFor);
                return "Loaded Hawaii call list " + Path.GetFileName(file) + ": " + list.Count.ToString() + " entries." + SkippedLinesNote(skipped);
            }
            catch (Exception ex)
            {
                return "Unable to load Hawaii call list " + Path.GetFileName(file) + ". " + ex.Message;
            }
        }

        /// <summary>
        /// When the logs load, ask for any call list that wasn't found in the log folder.
        /// The HQP can't load without the Hawaii call list: it is used while the logs
        /// load. The bad call list is optional: the user can go on without it, and isn't
        /// asked again for that folder.
        /// </summary>
        /// <returns>true if the logs can load</returns>
        private bool AskForMissingCallLists(string folder)
        {
            if (ActiveContest == ContestName.HQP && LogProcessor.HawaiiCallList == null)
            {
                DialogResult answer = MessageBox.Show(this,
                    "No Hawaii call list (for example 2026_HiCalls.csv) was found in the log folder. The Hawaii QSO Party logs can't be loaded without it." +
                    Environment.NewLine + Environment.NewLine +
                    "Choose the file now?",
                    "Hawaii call list needed", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning);

                if (answer != DialogResult.OK || !ChooseCallListFile(OpenHawaiiCallFileDialog, out string file))
                {
                    return false;
                }

                UpdateLabel(LoadHawaiiCallList(file, folder));

                if (LogProcessor.HawaiiCallList == null)
                {
                    return false;
                }
            }

            if (BadCallList == null && !SameFolder(BadCallListDeclinedFor, folder))
            {
                DialogResult answer = MessageBox.Show(this,
                    "No bad call list (for example 2026BadGood.csv) was found in the log folder." +
                    Environment.NewLine + Environment.NewLine +
                    "Choose the file now? Choose No to go on without a bad call list.",
                    "Bad call list", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                if (answer == DialogResult.Yes && ChooseCallListFile(OpenCSVFileDialog, out string file))
                {
                    UpdateLabel(LoadBadCallList(file, folder));
                }

                if (BadCallList == null)
                {
                    // don't ask again each time this folder reloads
                    BadCallListDeclinedFor = folder;
                }
            }

            return true;
        }

        private bool ChooseCallListFile(OpenFileDialog dialog, out string file)
        {
            file = null;

            if (!string.IsNullOrEmpty(LogSourceFolder) && Directory.Exists(LogSourceFolder))
            {
                dialog.InitialDirectory = LogSourceFolder;
            }

            if (dialog.ShowDialog(this) == DialogResult.OK && File.Exists(dialog.FileName))
            {
                file = dialog.FileName;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Lines for the analysis list showing which call lists are used.
        /// </summary>
        private void ShowCallListsInAnalysis()
        {
            UpdateListViewAnalysis("Bad call list: " + (BadCallListFile == null ? "none" : Path.GetFileName(BadCallListFile)), "", "", false);

            if (ActiveContest == ContestName.HQP)
            {
                UpdateListViewAnalysis("Hawaii call list: " + (HawaiiCallListFile == null ? "none" : Path.GetFileName(HawaiiCallListFile)), "", "", false);
            }
        }

        /// <summary>
        /// Load a new Hawaii call list and reload the folder so it is used.
        /// </summary>
        private void ButtonLoadHawaiiCalls_Click(object sender, EventArgs e)
        {
            if (Busy)
            {
                return;
            }

            if (!ChooseCallListFile(OpenHawaiiCallFileDialog, out string file))
            {
                return;
            }

            // keep the current list if the new one can't be read
            ILookup<string, string> previous = LogProcessor.HawaiiCallList;
            string previousFile = HawaiiCallListFile;
            string previousChosenFor = HawaiiCallListChosenFor;

            string message = LoadHawaiiCallList(file, LogSourceFolder);

            if (LogProcessor.HawaiiCallList == null || HawaiiCallListFile != file)
            {
                SetHawaiiCallList(previous, previousFile, previousChosenFor);
                UpdateLabel(message);
                return;
            }

            if (!string.IsNullOrEmpty(LogSourceFolder) && Directory.Exists(LogSourceFolder))
            {
                OpenLogFolder(LogSourceFolder);
            }

            UpdateLabel(message);
        }

        /// <summary>
        /// " 2 lines without two values were skipped." or nothing.
        /// </summary>
        private static string SkippedLinesNote(int skipped)
        {
            switch (skipped)
            {
                case 0:
                    return "";
                case 1:
                    return " 1 line without two values was skipped.";
                default:
                    return " " + skipped.ToString() + " lines without two values were skipped.";
            }
        }

        /// <summary>
        /// Read a list of call sign pairs, one per line: the call, then a second
        /// value (the correct call for the bad call list, the district for the
        /// Hawaii call list). The first line decides whether commas or spaces
        /// separate them. Blank lines are ignored; a line without two values is
        /// skipped and counted. Both values are trimmed and upper case, as the
        /// calls in the QSOs are.
        /// </summary>
        /// <param name="fileName"></param>
        /// <param name="skipped">lines that were not blank but had no second value</param>
        /// <returns>the second values looked up by call</returns>
        private static ILookup<string, string> ReadCallPairFile(string fileName, out int skipped)
        {
            List<string> lineList = File.ReadAllLines(fileName)
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .ToList();

            // the first line decides the delimiter
            char[] delimiter = lineList.Count > 0 && lineList[0].IndexOf(',') != -1 ? new[] { ',' } : new[] { ' ', '\t' };

            List<string[]> pairs = lineList
                .Select(line => line.Split(delimiter, StringSplitOptions.RemoveEmptyEntries)
                    .Select(value => value.Trim().ToUpperInvariant())
                    .Where(value => value.Length > 0)
                    .ToArray())
                .ToList();

            skipped = pairs.Count(p => p.Length < 2);

            return pairs
                .Where(p => p.Length >= 2)
                .ToLookup(p => p[0], p => p[1]);
        }

        #endregion

        #region Pre Analysis Reports

        /// <summary>
        /// Handle button click.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void ButtonPreScoreReports_Click(object sender, EventArgs e)
        {
            if (Busy || PrintManager == null)
            {
                return;
            }

            CreateCallNameFile();
        }

        /// <summary>
        /// Start the background worker to create the pre-analysis reports.
        /// </summary>
        private void CreateCallNameFile()
        {
            // before analysis the report covers the logs that are included
            if (!AnalysisStarted)
            {
                ContestLogs = IncludedLogs();
            }

            UpdateListViewAnalysis("", "", "", true);

            ResetProgressBar(true);

            BackgroundWorkerPreAnalysis.RunWorkerAsync();
        }

        /// <summary>
        /// Create a report with all the calls and all the names and summarize
        /// how many times each call and each name is referenced in other logs.
        /// Should this be called form the print manager ???
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BackgroundWorkerPreAnalysis_DoWork(object sender, DoWorkEventArgs e)
        {
            // calls with <= 3 hits
            string session = Session.ToString();

            // list of all call/name pairs
            UpdateLabel("Listing unique call and name pairs");
            PrintManager.PrintPreAnalysisReport(ReportFolder, session, ContestLogs);
        }

        private void BackgroundWorkerPreAnalysis_ProgressChanged(object sender, ProgressChangedEventArgs e)
        {

        }

        private void BackgroundWorkerPreAnalysis_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            if (e.Error != null)
            {
                UpdateLabel("Pre-analysis report failed. " + e.Error.Message);
            }
            else
            {
                UpdateLabel("Pre-analysis report completed. It is in " + ReportFolder);
            }
        }

        #endregion

        #region Compare Logs

        /// <summary>
        /// Press Enter in either call sign box to compare.
        /// </summary>
        private void TextBoxCompare_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ButtonCompareLogs.PerformClick();
            }
        }

        /// <summary>
        /// Compare two logs.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void ButtonCompareLogs_Click(object sender, EventArgs e)
        {
            if (ContestLogs == null || ContestLogs.Count() == 0)
            {
                MessageBox.Show("You must load and analyze the logs before you can compare.", "Missing Log Files", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrEmpty(TextBoxLog1.Text) || string.IsNullOrEmpty(TextBoxLog2.Text))
            {
                MessageBox.Show("You must enter both call signs before you can compare.", "Missing Call Sign", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            CompareLogs(TextBoxLog1.Text.Trim(), TextBoxLog2.Text.Trim());
        }

        /// <summary>
        /// Find the two logs to compare.
        /// </summary>
        /// <param name="call1"></param>
        /// <param name="call2"></param>
        private void CompareLogs(string call1, string call2)
        {
            ContestLog log1 = null;
            ContestLog log2 = null;
            int group = 0;
            string message = string.Format("The log for {0} could not be found.", call1);

            ListViewCompare.Items.Clear();
            ListViewCompare.Groups.Clear();

            ListViewCompare.Groups.Add(new ListViewGroup(call1, HorizontalAlignment.Left));
            ListViewCompare.Groups.Add(new ListViewGroup(call2, HorizontalAlignment.Left));

            TabControlMain.SelectTab(TabPageCompare);

            log1 = (ContestLog)ContestLogs.FirstOrDefault(q => q.LogOwner == call1);
            log2 = (ContestLog)ContestLogs.FirstOrDefault(q => q.LogOwner == call2);

            if (log1 != null)
            {
                List<QSO> list1 = log1.QSOCollection.Where(q => q.OperatorCall == call1 && q.ContactCall == call2).ToList();
                if (list1 != null && list1.Count > 0)
                {
                    group = 0;

                    foreach (QSO qso in list1)
                    {
                        UpdateListViewCompare(qso, group);
                    }
                }
            }
            else
            {
                MessageBox.Show(message, "Unable to find log", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            if (log2 != null)
            {
                List<QSO> list2 = log2.QSOCollection.Where(q => q.ContactCall == call1 && q.OperatorCall == call2).ToList();
                if (list2 != null && list2.Count > 0)
                {
                    group = 1;

                    foreach (QSO qso in list2)
                    {
                        UpdateListViewCompare(qso, group);
                    }
                }
            }
            else
            {
                message = string.Format("The log for {0} could not be found.", call2);
                MessageBox.Show(message, "Unable to find log", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="qso"></param>
        /// <param name="group"></param>
        private void UpdateListViewCompare(QSO qso, int group)
        {
            ListViewItem item = new ListViewItem(qso.Band.ToString())
            {
                Group = ListViewCompare.Groups[group]
            };

            switch (ActiveContest)
            {
                case ContestName.CW_OPEN:
                    item.SubItems.Add(EnumHelper.GetDescription(qso.Mode));
                    item.SubItems.Add(qso.QsoDate.ToString());
                    item.SubItems.Add(qso.QsoTime.ToString());
                    item.SubItems.Add(qso.SentSerialNumber.ToString());
                    item.SubItems.Add(qso.OperatorEntity);
                    item.SubItems.Add(qso.ContactCall);
                    item.SubItems.Add(qso.ReceivedSerialNumber.ToString());
                    item.SubItems.Add(qso.ContactName);
                    break;
                case ContestName.HQP:
                    item.SubItems.Add(EnumHelper.GetDescription(qso.Mode));
                    item.SubItems.Add(qso.QsoDate.ToString());
                    item.SubItems.Add(qso.QsoTime.ToString());
                    item.SubItems.Add("");
                    item.SubItems.Add(qso.OperatorEntity);
                    item.SubItems.Add(qso.ContactCall);
                    item.SubItems.Add("");
                    item.SubItems.Add(qso.ContactEntity);
                    break;
            }

            ListViewCompare.Items.Insert(0, item);
        }

        #endregion

        #region Search Logs

        /// <summary>
        /// Press Enter in the call sign box to search.
        /// </summary>
        private void TextBoxLogSearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                if (buttonLogSearch.Enabled)
                {
                    buttonLogSearch.PerformClick();
                }
            }
        }

        /// <summary>
        /// Search for all logs a specific call sign is in.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void ButtonLogSearch_Click(object sender, EventArgs e)
        {
            string sourceCall = textBoxLogSearch.Text.Trim();

            TabControlMain.SelectTab(TabPageSearchLogs);
            ListViewLogSearch.Items.Clear();

            if (sourceCall != "")
            {
                foreach (ContestLog contestLog in ContestLogs)
                {
                    List<QSO> qsoList = contestLog.QSOCollection.Where(q => q.ContactCall == sourceCall).ToList();
                    if (qsoList.Count > 0)
                    {
                        foreach (QSO qso in qsoList)
                        {
                            UpdateListViewLogSearch(qso, false);
                        }
                    }
                }
            }
        }

        #endregion
    } // end class
}
