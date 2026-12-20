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
        private const string LOG_ANALYSER_INSPECT_FOLDER_PATH = @"Inspect";
        private const string LOG_ANALYSER_REPORT_FOLDER_PATH = @"Report";
        private const string LOG_ANALYSER_REVIEW_FOLDER_PATH = @"Review";
        private const string LOG_ANALYSER_SCORE_FOLDER_PATH = @"Score";
        // logs corrected on Log status; unlike the other folders it is kept when logs are loaded
        private const string LOG_ANALYSER_CORRECTED_FOLDER_PATH = @"Corrected";

        // set the actual folders to use
        private readonly string BaseInspectFolder = LOG_ANALYSER_INSPECT_FOLDER_PATH;
        private readonly string BaseReportFolder = LOG_ANALYSER_REPORT_FOLDER_PATH;
        private readonly string BaseReviewFolder = LOG_ANALYSER_REVIEW_FOLDER_PATH;
        private readonly string BaseScoreFolder = LOG_ANALYSER_SCORE_FOLDER_PATH;

        private string InspectFolder = null;
        private string ReportFolder = null;
        private string ReviewFolder = null;
        private string ScoreFolder = null;
        private string CorrectedFolder = null;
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
        /// The QRZ.com session for station lookups. Only the HQP uses it; the logon
        /// is made the first time an HQP folder is opened (EnsureQrzLogon).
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
            /// <summary>Loaded from the Corrected folder in place of the original.</summary>
            public bool FromCorrected;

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
            Icon = Program.AppIcon;

            StartupFolder = startupFolder;

            // Windows Forms scales control sizes but not list column widths
            ScaleListColumns(DeviceDpi / 96f);
            DpiChanged += (s, e) => ScaleListColumns((float)e.DeviceDpiNew / e.DeviceDpiOld);

            UpgradeSettings();
            RestoreWindowBounds();
            FormClosing += MainForm_FormClosing;
            ShowQrzState();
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

            foreach (ListView listView in new ListView[] { ListViewLoad, ListViewAnalysis, ListViewScore, ListViewCompare, ListViewLogSearch, ListViewCallsAsLogged }.Where(l => l != null))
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
        /// <summary>
        /// The analyzer's version, for example 3.0.7.0, with " Debug" for a Debug
        /// build. Shown in the window title, the run info file and the PDF score
        /// sheet, so results can be traced to the build that made them.
        /// </summary>
        private static string VersionText
        {
            get
            {
                string version = Assembly.GetExecutingAssembly().GetName().Version.ToString();
#if DEBUG
                version += " Debug";
#endif
                return version;
            }
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            // the version, so a screenshot shows which build was used
            Text = "W6OP Contest Log Analyzer (" + VersionText + ")";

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

            // the Scoring list sorts by the column clicked; the call column by call sign
            ListViewColumnSorter.Attach(ListViewScore, (item, column) =>
                column == 0 && item.Tag is ContestLog log ? log.LogOwner : (column < item.SubItems.Count ? item.SubItems[column].Text : ""));

            // Log status sorts the same way: the check box column puts excluded logs first
            // (the first click is A to Z), and ties go by file name
            ListViewColumnSorter.Attach(ListViewLoad, (item, column) =>
                column == 0 ? (item.Checked ? "included" : "excluded") : (column < item.SubItems.Count ? item.SubItems[column].Text : ""), 1);

            // and Analysis: log rows by call or QSO counts, status lines stay on top
            ListViewColumnSorter.Attach(ListViewAnalysis);

            // Compare logs and Log search sort the same way; the date and time columns
            // sort by the QSO time, which also orders rows that are equal in a column
            ListViewColumnSorter.Attach(ListViewCompare, (item, column) =>
                (column == 2 || column == 3) && item.Tag is QSO qso ? qso.QSODateTime.ToString("s") : (column < item.SubItems.Count ? item.SubItems[column].Text : ""), 2);
            ListViewColumnSorter.Attach(ListViewLogSearch, (item, column) =>
                column == 4 && item.Tag is QSO qso ? qso.QSODateTime.ToString("s") : (column < item.SubItems.Count ? item.SubItems[column].Text : ""), 4);

            // double-click a log to correct it
            ListViewLoad.ItemDoubleClick += ListViewLoad_ItemDoubleClick;
            // or right-click it for Edit log
            ListViewLoad.ContextMenuStrip = CreateLogMenu();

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
        private void MainForm_Shown(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(StartupFolder) && Directory.Exists(StartupFolder))
            {
                OpenLogFolder(StartupFolder);
            }
        }

        /// <summary>
        /// HQP only: make sure there is a QRZ.com logon, which the HQP needs to turn
        /// grids into states. Asked for the first time an HQP folder is opened; the
        /// CW Open doesn't use QRZ.com. Logs on with the logon saved in Windows
        /// Credential Manager; if there is none, or QRZ.com doesn't accept it, asks
        /// for one.
        /// </summary>
        /// <returns>False if the user cancelled, so the HQP logs can't be loaded.</returns>
        private bool EnsureQrzLogon()
        {
            if (QrzUserId != null)
            {
                return true;
            }

            string userId = null;
            string message = null;

            try
            {
                if (QrzCredentialStore.TryRead(out userId, out string password))
                {
                    UpdateLabel("Logging on to QRZ.com");
                    StatusStripMain.Refresh();
                    Cursor = Cursors.WaitCursor;
                    try
                    {
                        // off the UI thread, as QrzSession does network I/O
                        Task.Run(() => QrzSession.Logon(userId, password)).GetAwaiter().GetResult();
                    }
                    finally
                    {
                        Cursor = Cursors.Default;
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

            return ShowQrzLogon(userId, message);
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
            ShowQrzState();
        }

        /// <summary>
        /// Show on the QRZ.com button whether QRZ.com accepted a logon: green with a
        /// check mark and the call when it did, the plain button when it hasn't yet.
        /// The session logs on again by itself when its key expires, so a logon
        /// stays good until the analyzer is closed.
        /// </summary>
        private void ShowQrzState()
        {
            bool loggedOn = QrzUserId != null;

            ButtonQrzLogon.Text = loggedOn ? "✓ QRZ.com: " + QrzUserId.ToUpperInvariant() : "QRZ.com logon…";
            ButtonQrzLogon.BackColor = loggedOn ? QrzLoggedOnBack : Theme.CardBack;
            ButtonQrzLogon.ForeColor = loggedOn ? Theme.Success : Theme.Text;
            ButtonQrzLogon.FlatAppearance.BorderColor = loggedOn ? Theme.Success : Theme.ControlBorder;
            ButtonQrzLogon.FlatAppearance.MouseOverBackColor = loggedOn ? QrzLoggedOnHover : Theme.WindowBack;
            ToolTipMain.SetToolTip(ButtonQrzLogon, loggedOn
                ? "Logged on to QRZ.com as " + QrzUserId.ToUpperInvariant() + ". Click to log on with another account."
                : "Not logged on to QRZ.com. The HQP needs a logon to look up grids; it is asked for when HQP logs are opened, or click to log on now.");
        }

        private static readonly Color QrzLoggedOnBack = ColorTranslator.FromHtml("#DFF6DD");
        private static readonly Color QrzLoggedOnHover = ColorTranslator.FromHtml("#C8EBC4");

        /// <summary>
        /// Log on to QRZ.com with another account, or change what is remembered.
        /// Cancelling keeps the current logon.
        /// </summary>
        private void ButtonQrzLogon_Click(object sender, EventArgs e)
        {
            ShowQrzLogon(QrzUserId, null);
        }

        // the Call lookup window; one at a time, kept until it is closed
        private CallLookupForm CallLookupWindow;

        /// <summary>
        /// Open the Call lookup window: one call sign looked up on QRZ.com. It logs on
        /// first if needed, and shows the Hawaii call list's district when HQP logs
        /// have been opened.
        /// </summary>
        private void ButtonCallLookup_Click(object sender, EventArgs e)
        {
            if (CallLookupWindow == null || CallLookupWindow.IsDisposed)
            {
                CallLookupWindow = new CallLookupForm(
                    QrzSession,
                    EnsureQrzLogon,
                    () => Busy,
                    call => LogProcessor?.HawaiiCallList?[call].FirstOrDefault());
            }

            CallLookupWindow.ShowOver(this);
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

            if (!EnsureOutputFolder(Detection.Contest))
            {
                ListLogsNotLoaded("Not loaded: choose where " + ContestTitle(Detection.Contest) + " results are saved");
                UpdateDetails();
                UpdateWorkflow();
                UpdateLabel("Logs not loaded. Choose an output folder, then click Reload.");
                return;
            }

            ActiveContest = Detection.Contest;
            Session = Detection.Session;

            SetupContestProperties();
            UseCorrectedCopies(files);

            // the HQP looks grids up on QRZ.com, so it needs a logon; the CW Open doesn't
            if (ActiveContest == ContestName.HQP && !EnsureQrzLogon())
            {
                ListLogsNotLoaded("Not loaded: the HQP needs a QRZ.com logon");
                UpdateDetails();
                UpdateWorkflow();
                UpdateLabel("Logs not loaded. The HQP needs a QRZ.com logon: click Reload, or the QRZ.com button in Tools, to log on.");
                return;
            }

            // the bad call list and, for the HQP, the Hawaii call list, from the folder;
            // anything missing is asked for now
            LoadCallListsFromFolder(folder);

            if (!AskForMissingCallLists(folder))
            {
                ListLogsNotLoaded("Not loaded: the Hawaii call list is needed");
                UpdateDetails();
                UpdateWorkflow();
                UpdateLabel("Logs not loaded. The Hawaii call list is needed: put it in the log folder and click Reload.");
                return;
            }

            LoadLogFiles();
        }

        /// <summary>
        /// A log corrected on Log status is kept in the Corrected folder and is loaded
        /// in place of the original, which is never changed. The logs are scanned again
        /// with the corrected copies, unless that would change the contest, year or session.
        /// </summary>
        private void UseCorrectedCopies(List<FileInfo> files)
        {
            if (!Directory.Exists(CorrectedFolder))
            {
                return;
            }

            bool replaced = false;
            List<FileInfo> toScan = new List<FileInfo>(files.Count);

            foreach (FileInfo file in files)
            {
                string corrected = Path.Combine(CorrectedFolder, file.Name);

                if (File.Exists(corrected))
                {
                    toScan.Add(new FileInfo(corrected));
                    replaced = true;
                }
                else
                {
                    toScan.Add(file);
                }
            }

            if (!replaced)
            {
                return;
            }

            DetectionResult detection = ContestDetector.Detect(toScan);

            if (detection.CanLoad && detection.Contest == ActiveContest && detection.Session == Session && detection.Year == ContestYear)
            {
                Detection = detection;
            }
        }

        private bool IsCorrectedCopy(FileInfo file)
        {
            return CorrectedFolder != null
                && string.Equals(file.DirectoryName?.TrimEnd('\\'), CorrectedFolder.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// The contest's name for messages.
        /// </summary>
        private static string ContestTitle(ContestName contest)
        {
            switch (contest)
            {
                case ContestName.HQP:
                    return "Hawaii QSO Party";
                case ContestName.CW_OPEN:
                    return "CW Open";
                default:
                    return "contest";
            }
        }

        /// <summary>
        /// The saved output folder for a contest. Each contest has its own, asked for
        /// the first time a folder of its logs is opened.
        /// </summary>
        private static string GetOutputFolder(ContestName contest)
        {
            switch (contest)
            {
                case ContestName.HQP:
                    return Properties.Settings.Default.OutputFolderHQP;
                case ContestName.CW_OPEN:
                    return Properties.Settings.Default.OutputFolderCWOpen;
                default:
                    return null;
            }
        }

        private static void SetOutputFolder(ContestName contest, string folder)
        {
            switch (contest)
            {
                case ContestName.HQP:
                    Properties.Settings.Default.OutputFolderHQP = folder;
                    break;
                case ContestName.CW_OPEN:
                    Properties.Settings.Default.OutputFolderCWOpen = folder;
                    break;
                default:
                    return;
            }

            Properties.Settings.Default.Save();
        }

        /// <summary>
        /// Make sure the contest has a saved output folder that still exists. The first
        /// time, or when the saved folder is gone, ask for one. False when the user cancels.
        /// </summary>
        private bool EnsureOutputFolder(ContestName contest)
        {
            string folder = GetOutputFolder(contest);

            if (!string.IsNullOrEmpty(folder) && Directory.Exists(folder))
            {
                return true;
            }

            string message = string.IsNullOrEmpty(folder)
                ? "Choose where " + ContestTitle(contest) + " results are saved."
                : "The " + ContestTitle(contest) + " output folder " + folder + " no longer exists. Choose where its results are saved.";

            return ChooseOutputFolder(contest, message);
        }

        /// <summary>
        /// Ask for the contest's output folder and save it. False when the user cancels.
        /// The dialog starts at the contest's folder; for a contest without one, at
        /// another contest's folder (or the single folder versions before 2026-12-10
        /// saved), else Documents.
        /// </summary>
        private bool ChooseOutputFolder(ContestName contest, string description)
        {
            string start = new[]
            {
                GetOutputFolder(contest),
                Properties.Settings.Default.OutputFolderHQP,
                Properties.Settings.Default.OutputFolderCWOpen,
                Properties.Settings.Default.OutputFolder
            }.FirstOrDefault(f => !string.IsNullOrEmpty(f) && Directory.Exists(f))
                ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

            using (FolderBrowserDialog dialog = new FolderBrowserDialog
            {
                Description = description + " A folder for each year is made inside it.",
                ShowNewFolderButton = true,
                SelectedPath = start
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK || string.IsNullOrEmpty(dialog.SelectedPath))
                {
                    return false;
                }

                SetOutputFolder(contest, dialog.SelectedPath);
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

            // each contest has its own output folder, so this changes the one for the
            // contest of the open log folder
            if (Detection == null || !Detection.ContestDetermined)
            {
                UpdateLabel("Open a log folder first: each contest has its own output folder.");
                return;
            }

            ContestName contest = Detection.Contest;
            bool logsLoaded = WorkflowStage >= 1 && !string.IsNullOrEmpty(LogSourceFolder) && Directory.Exists(LogSourceFolder);

            if (logsLoaded && MessageBox.Show(this,
                    "Changing the output folder loads the logs again. Analysis and scoring will need to be run again. Continue?",
                    "Change output folder", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
            {
                return;
            }

            string previous = GetOutputFolder(contest);

            if (!ChooseOutputFolder(contest, "Choose where " + ContestTitle(contest) + " results are saved."))
            {
                return;
            }

            UpdateDetails();

            if (logsLoaded && !string.Equals(previous, GetOutputFolder(contest), StringComparison.OrdinalIgnoreCase))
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

            BaseFolder = Path.Combine(GetOutputFolder(ActiveContest), contestName + "_" + ContestYear.ToString());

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

            InspectFolder = Path.Combine(BaseFolder, BaseInspectFolder);
            ReportFolder = Path.Combine(BaseFolder, BaseReportFolder);
            ReviewFolder = Path.Combine(BaseFolder, BaseReviewFolder);
            ScoreFolder = Path.Combine(BaseFolder, BaseScoreFolder);
            CorrectedFolder = Path.Combine(BaseFolder, LOG_ANALYSER_CORRECTED_FOLDER_PATH);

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
        /// Sort the logs into ones to load and ones with header problems, and load them
        /// on another thread.
        /// </summary>
        private void LoadLogFiles()
        {
            string contestName = ContestDetector.DescribeContest(ActiveContest);

            LogEntries.Clear();
            ContestLogs = new List<ContestLog>(500);
            LoadedLogs = new List<ContestLog>(500);

            foreach (LogScan scan in Detection.Logs)
            {
                LogEntry entry = new LogEntry { File = scan.File, Included = true, FromCorrected = IsCorrectedCopy(scan.File) };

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
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Unable to prepare the output folders", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            PrintManager.InspectionFolder = InspectFolder;
            PrintManager.ReportFolder = ReportFolder;
            PrintManager.ReviewFolder = ReviewFolder;
            PrintManager.ScoreFolder = ScoreFolder;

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
            foreach (string folder in new[] { InspectFolder, ReportFolder, ReviewFolder, ScoreFolder })
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, true);
                }

                Directory.CreateDirectory(folder);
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

            // in file name order: corrected copies are in another folder but keep their place
            foreach (LogEntry entry in entries.OrderBy(x => x.FileName.ToUpper()))
            {
                LoadEntry(entry, ContestLogs);
            }
        }

        /// <summary>
        /// Build one log into contestLogs and set its Log status line: loaded with any
        /// notes, or excluded automatically when it can't be read.
        /// </summary>
        private void LoadEntry(LogEntry entry, List<ContestLog> contestLogs)
        {
            int countBefore = contestLogs.Count;

            // read the corrected copy if there is one, else the original; it is only read,
            // and a log that fails is copied to Inspect
            string failedFile = LogProcessor.BuildContestLog(entry.File, contestLogs, Session);

            if (failedFile != null || contestLogs.Count == countBefore)
            {
                entry.Log = null;
                entry.Kind = LogEntryKind.AutoExcluded;
                entry.Included = false;
                entry.HasWarning = true;
                entry.HasError = false;
                entry.Message = "Excluded automatically" + (entry.FromCorrected ? " (corrected copy)" : "") + ": "
                    + FailSummary(LogProcessor.FailReason) + ". Copy placed in Inspect";
                return;
            }

            entry.Log = contestLogs[contestLogs.Count - 1];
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

            if (entry.Log.HeaderNameMissing)
            {
                notes.Add("No operator name (NAME:) in the header, so the sent name can't be checked");
            }

            if (entry.Log.HeaderNameMismatchQSOs.Count > 0)
            {
                notes.Add(HeaderNameNote(entry.Log));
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

            string loaded = entry.FromCorrected ? "Loaded from Corrected" : "Loaded";
            entry.HasWarning = notes.Count > 0;
            entry.HasError = entry.Log.HeaderProblems.Count > 0;
            entry.Message = notes.Count == 0 ? loaded : loaded + ". " + string.Join(". ", notes);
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
        /// The Log status note for a CW Open log whose sent name is not the header
        /// NAME: or a word of it.
        /// </summary>
        private static string HeaderNameNote(ContestLog contestLog)
        {
            List<QSO> mismatches = contestLog.HeaderNameMismatchQSOs;
            string sentNames = string.Join(", ", mismatches
                .Select(q => q.OperatorName)
                .Distinct(StringComparer.OrdinalIgnoreCase));

            return "Sent name not in NAME: " + contestLog.HeaderName + ", "
                + mismatches.Count.ToString() + (mismatches.Count == 1 ? " QSO sent " : " QSOs sent ") + sentNames;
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

                if (contestLog.HeaderNameMissing)
                {
                    lines.Add("The log has no operator name (NAME:) in the header.");
                    lines.Add("Every QSO's sent name must be the NAME: in the header, or one word of it, so without NAME: the sent name can't be checked.");
                    lines.Add("Add the NAME: line to the header.");
                    lines.Add("");
                }

                if (contestLog.HeaderNameMismatchQSOs.Count > 0)
                {
                    lines.Add("Every QSO's sent name must be the NAME: in the header, or one word of it.");
                    lines.Add("NAME: " + contestLog.HeaderName);
                    lines.Add("");
                    lines.Add(contestLog.HeaderNameMismatchQSOs.Count.ToString()
                        + (contestLog.HeaderNameMismatchQSOs.Count == 1 ? " QSO sent" : " QSOs sent") + " another name:");
                    lines.AddRange(contestLog.HeaderNameMismatchQSOs.Select(q => q.RawQSO));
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

                lines.Add("Exclude the log on Log status, or double-click it there to correct it. The corrected copy is saved in the Corrected folder and the original in " + LogSourceFolder + " is not changed.");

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

            EnableControl(ButtonCallsAsLogged, true);
            EnableControl(buttonLogSearch, true);

            UpdateDetails();
            UpdateWorkflow();

            UpdateLabel(BlockReason() == null
                ? LoadedLogs.Count.ToString() + " logs loaded. Ready to analyze."
                : "Logs loaded. Fix the problems on Log status before analysis: double-click a log to correct it.");
        }

        #endregion

        #region Correct a Log

        /// <summary>
        /// The right-click menu on Log status: Edit log opens the log under the
        /// mouse for correcting, the same as a double-click.
        /// </summary>
        private ContextMenuStrip CreateLogMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            ToolStripMenuItem editItem = new ToolStripMenuItem("Edit log…");
            LogEntry menuEntry = null;

            menu.Items.Add(editItem);

            menu.Opening += (sender, e) =>
            {
                ListViewItem item = ListViewLoad.HitTest(ListViewLoad.PointToClient(MousePosition)).Item;
                menuEntry = item?.Tag as LogEntry;

                if (menuEntry == null)
                {
                    e.Cancel = true;
                    return;
                }

                item.Selected = true;
                item.Focused = true;
                editItem.Text = "Edit " + menuEntry.FileName + "…";
                editItem.Enabled = !Busy && menuEntry.Kind != LogEntryKind.NotLoaded && CorrectedFolder != null;
            };

            editItem.Click += (sender, e) =>
            {
                if (menuEntry != null)
                {
                    EditLog(menuEntry);
                }
            };

            return menu;
        }

        /// <summary>
        /// Double-click a log on Log status to correct it in the log editor.
        /// </summary>
        private void ListViewLoad_ItemDoubleClick(object sender, ItemDoubleClickEventArgs e)
        {
            if (e.Item.Tag is LogEntry entry)
            {
                EditLog(entry);
            }
        }

        /// <summary>
        /// Show the log in the log editor. "Save and check" saves the corrected copy
        /// in the Corrected folder, which loading uses in place of the original, so
        /// the original is never changed; the log is then checked again.
        /// </summary>
        private void EditLog(LogEntry entry)
        {
            if (Busy)
            {
                UpdateLabel("Wait for the current step to finish before correcting a log.");
                return;
            }

            if (entry.Kind == LogEntryKind.NotLoaded || CorrectedFolder == null || InspectFolder == null)
            {
                UpdateLabel(entry.FileName + " was not loaded, so it can't be corrected here.");
                return;
            }

            if (AnalysisStarted && MessageBox.Show(
                    "Analysis has already started. When you save the corrected log, all the logs are loaded again "
                    + "and the analysis must be run again.\n\nCorrect " + entry.FileName + "?",
                    "Correct a log", MessageBoxButtons.OKCancel, MessageBoxIcon.Information) != DialogResult.OK)
            {
                return;
            }

            string corrected = Path.Combine(CorrectedFolder, entry.FileName);
            // a log already corrected opens its corrected copy
            string readPath = File.Exists(corrected) ? corrected : entry.File.FullName;

            LogEditorForm editor;
            try
            {
                editor = new LogEditorForm("Correct " + entry.FileName, readPath, corrected, ProblemText(entry), ProblemLines(entry));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show(ex.Message, "Unable to open the log", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            using (editor)
            {
                if (editor.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
            }

            ApplyCorrection(entry);
        }

        /// <summary>
        /// What is wrong with a log, for the log editor: its Log status note without
        /// "Loaded" in front or where its copy was placed.
        /// </summary>
        private static string ProblemText(LogEntry entry)
        {
            string text = entry.Message ?? "";

            foreach (string prefix in new[] { "Loaded from Corrected. ", "Loaded. ", "Loaded from Corrected", "Loaded" })
            {
                if (text.StartsWith(prefix, StringComparison.Ordinal))
                {
                    text = text.Substring(prefix.Length);
                    break;
                }
            }

            foreach (string suffix in new[] { ". Copy placed in Review", ". Copy placed in Inspect" })
            {
                if (text.EndsWith(suffix, StringComparison.Ordinal))
                {
                    text = text.Substring(0, text.Length - suffix.Length);
                }
            }

            text = text.Trim();
            return text.Length == 0 ? null : text + (text.EndsWith(".") ? "" : ".");
        }

        /// <summary>
        /// The start of the lines to show first in the log editor: the header lines
        /// with a value that is not valid, then the first QSO that needs review.
        /// </summary>
        private static List<string> ProblemLines(LogEntry entry)
        {
            List<string> lines = new List<string>();
            ContestLog contestLog = entry.Log;

            if (contestLog == null)
            {
                return lines;
            }

            foreach (string problem in contestLog.HeaderProblems)
            {
                // "CATEGORY-ASSISTED: NON ASSISTED is not a valid value"
                int colon = problem.IndexOf(':');
                if (colon > 0)
                {
                    lines.Add(problem.Substring(0, colon + 1));
                }
            }

            if (contestLog.SentNameMismatchQSOs.Count > 0)
            {
                lines.Add(contestLog.SentNameMismatchQSOs[0].RawQSO);
            }

            if (contestLog.HeaderNameMissing || contestLog.HeaderNameMismatchQSOs.Count > 0)
            {
                // an empty NAME: line, or the one whose name the QSOs don't send
                lines.Add("NAME:");
            }

            if (contestLog.HeaderNameMismatchQSOs.Count > 0)
            {
                lines.Add(contestLog.HeaderNameMismatchQSOs[0].RawQSO);
            }

            if (contestLog.SentEntityMismatchQSOs.Count > 0)
            {
                lines.Add(contestLog.SentEntityMismatchQSOs[0].RawQSO);
            }

            return lines;
        }

        /// <summary>
        /// A corrected log was saved: check it again on its own, or load all the logs
        /// again when that's needed (analysis has started, or the log had a problem
        /// that kept it from loading at all).
        /// </summary>
        private void ApplyCorrection(LogEntry entry)
        {
            if (AnalysisStarted || (entry.Kind != LogEntryKind.Loaded && entry.Kind != LogEntryKind.AutoExcluded))
            {
                OpenLogFolder(LogSourceFolder);
                return;
            }

            try
            {
                RecheckLog(entry);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show(ex.Message + "\n\nThe corrected copy is saved; click Reload to check it.",
                    "Unable to check the log", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            RefreshLogItem(entry);

            // the loaded logs, in the order they were loaded, without the old copy
            LoadedLogs = LogEntries
                .Where(l => l.Kind == LogEntryKind.Loaded && l.Log != null)
                .OrderBy(l => l.FileName.ToUpper())
                .Select(l => l.Log)
                .ToList();
            ContestLogs = LoadedLogs.ToList();
            LogProcessor.RebuildDictionaries(LoadedLogs);

            UpdateDetails();
            UpdateWorkflow();

            UpdateLabel(entry.FileName + " checked again: " + entry.Message
                + (BlockReason() == null ? ". Ready to analyze." : ""));
        }

        /// <summary>
        /// Load the corrected copy of one log in place of the copy loaded before.
        /// </summary>
        private void RecheckLog(LogEntry entry)
        {
            FileInfo corrected = new FileInfo(Path.Combine(CorrectedFolder, entry.FileName));

            // old Review and Inspect copies of the log are replaced by what this check finds
            foreach (string stale in new[]
            {
                Path.Combine(ReviewFolder, entry.FileName),
                Path.Combine(ReviewFolder, entry.FileName + ".txt"),
                Path.Combine(InspectFolder, entry.FileName),
                Path.Combine(InspectFolder, entry.FileName + ".txt")
            })
            {
                if (File.Exists(stale))
                {
                    File.Delete(stale);
                }
            }

            entry.File = corrected;
            entry.FromCorrected = true;
            LoadEntry(entry, new List<ContestLog>(1));
        }

        /// <summary>
        /// Show a log's new status on Log status without listing every log again.
        /// </summary>
        private void RefreshLogItem(LogEntry entry)
        {
            foreach (ListViewItem item in ListViewLoad.Items)
            {
                if (item.Tag == entry)
                {
                    PopulatingLogList = true;
                    try
                    {
                        item.Checked = entry.Included;
                    }
                    finally
                    {
                        PopulatingLogList = false;
                    }

                    StyleLogItem(item);
                    return;
                }
            }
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
                return "Correct the logs marked in red: double-click one on Log status to edit it. Or uncheck Include to leave them out.";
            }

            int needReview = LogEntries.Count(l => l.Kind == LogEntryKind.Loaded && l.Included && l.Log != null && l.Log.NeedsReview);
            if (needReview > 0)
            {
                return needReview.ToString() + (needReview == 1 ? " log needs" : " logs need")
                    + " review: see the notes on Log status. Uncheck Include to leave "
                    + (needReview == 1 ? "it" : "them") + " out, or double-click " + (needReview == 1 ? "it" : "one") + " to correct it.";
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

            // each contest has its own output folder: show the one for the open folder's contest
            bool contestKnown = Detection != null && Detection.ContestDetermined;
            string outputFolder = contestKnown ? GetOutputFolder(Detection.Contest) : null;
            if (!contestKnown)
            {
                FactOutput.Set("Set for each contest", FactStyle.NotSet);
                ToolTipMain.SetToolTip(FactOutput, "Each contest has its own output folder, asked for the first time its logs are opened");
            }
            else if (string.IsNullOrEmpty(outputFolder))
            {
                FactOutput.Set("Asked for on first load", FactStyle.NotSet);
                ToolTipMain.SetToolTip(FactOutput, "Click to choose where " + ContestTitle(Detection.Contest) + " results are saved");
            }
            else
            {
                string resultsFolder = ActiveContest == Detection.Contest && BaseFolder != null ? BaseFolder : outputFolder;
                FactOutput.Set(outputFolder, Directory.Exists(outputFolder) ? FactStyle.Normal : FactStyle.Warning);
                ToolTipMain.SetToolTip(FactOutput, resultsFolder + Environment.NewLine + "Click to change where " + ContestTitle(Detection.Contest) + " results are saved");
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

            DateTime scoredAt = DateTime.Now;

            PrintFinalScoreReport(scoredAt);
            UpdateListViewAnalysis("-----------------------", "", "", false);
            UpdateListViewScore("Final score report has been generated.", false);

            WriteRunInfo(scoredAt);
        }

        /// <summary>
        /// Writes "Run info.txt" in the contest's output folder (for example
        /// HQP_2026) each time the logs are scored: the analyzer version, when the
        /// logs were scored, which logs and call lists were used, and for the HQP
        /// whether QRZ.com lookups failed. Results can then be traced to the build
        /// and the inputs that made them (added 2026-12-13, after results from an
        /// older build were taken for current ones).
        /// </summary>
        private void WriteRunInfo(DateTime scoredAt)
        {
            try
            {
                List<string> lines = new List<string>
                {
                    "W6OP Contest Log Analyzer " + VersionText,
                    "Scored: " + scoredAt.ToString("yyyy-MM-dd HH:mm") + " local time (" + scoredAt.ToUniversalTime().ToString("yyyy-MM-dd HH:mm") + " UTC)",
                    "Contest: " + (ActiveContest == ContestName.HQP ? "Hawaii QSO Party " + ContestYear : "CW Open " + ContestYear + ", " + EnumHelper.GetDescription(Session)),
                    "Log folder: " + (LogSourceFolder ?? "unknown"),
                    ""
                };

                List<LogEntry> included = LogEntries.Where(l => l.Kind == LogEntryKind.Loaded && l.Included).ToList();
                int checkLogs = ContestLogs.Count(l => l.IsCheckLog);

                lines.Add("Log files in the folder: " + LogEntries.Count);
                lines.Add("Logs analyzed: " + ContestLogs.Count + (checkLogs > 0 ? " (" + checkLogs + " check log" + (checkLogs == 1 ? "" : "s") + ", not scored)" : ""));
                lines.Add("Corrected copies used: " + Names(included.Where(l => l.FromCorrected)));
                lines.Add("Left out (unchecked on Log status): " + Names(LogEntries.Where(l => l.Kind == LogEntryKind.Loaded && !l.Included)));
                lines.Add("Couldn't be used: " + Names(LogEntries.Where(l => l.Kind != LogEntryKind.Loaded && l.Kind != LogEntryKind.Pending)));
                lines.Add("");

                if (ActiveContest == ContestName.HQP)
                {
                    lines.Add("Hawaii call list: " + (HawaiiCallListFile ?? "none"));
                    lines.Add("Bad call list: " + (BadCallListFile ?? "none"));

                    int lookupFailed = ContestLogs.Sum(l => l.QSOCollection.Count(q => q.ContactQrzLookupFailed));
                    lines.Add(lookupFailed == 0
                        ? "QRZ.com: no lookup failed"
                        : "QRZ.com: the lookup failed for " + lookupFailed + " QSO" + (lookupFailed == 1 ? "" : "s") + "; their grids were converted from the call sign prefix");
                }

                File.WriteAllLines(Path.Combine(BaseFolder, "Run info.txt"), lines);
            }
            catch (Exception ex)
            {
                ShowReportError(ex.Message);
            }
        }

        /// <summary>
        /// "none", or how many logs and their file names.
        /// </summary>
        private static string Names(IEnumerable<LogEntry> entries)
        {
            List<string> names = entries.Select(l => l.File.Name).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
            return names.Count == 0 ? "none" : names.Count + " (" + string.Join(", ", names) + ")";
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

            EnableControl(ButtonCallsAsLogged, false);
            CloseCallsAsLogged();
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

                // a log row has its two QSO counts; anything else is a status line, which
                // stays above the logs when the list is sorted
                if (!int.TryParse(count, out _) || !int.TryParse(validCount, out _))
                {
                    item.Tag = new ListViewColumnSorter.Message();
                }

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
                validQsoCount = contestLog.QSOCollection.Where(q => q.CountsForScore).ToList().Count();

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
                item.Tag = contestLog;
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
                item.Tag = new ListViewColumnSorter.Message();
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
                item.Tag = qso;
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
            // a log row carries its log; status lines carry none
            if (ListViewScore.SelectedItems.Count > 0 && ListViewScore.SelectedItems[0].Tag is ContestLog contestLog)
            {
                QSOForm form = new QSOForm(new List<ContestLog> { contestLog });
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
        private void PrintFinalScoreReport(DateTime scoredAt)
        {
            PDFGenerator pdfGenerator = new PDFGenerator(ActiveContest, ContestYear)
            {
                ScoreFolder = ScoreFolder,
                FooterText = "W6OP Contest Log Analyzer " + VersionText + ", scored " + scoredAt.ToString("yyyy-MM-dd HH:mm")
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

        #region Calls as logged

        private ViewPage TabPageCallsAsLogged;
        private ListView ListViewCallsAsLogged;
        private TextBox TextBoxCallsAsLoggedSearch;
        private Label LabelCallsAsLoggedSubtitle;
        private Label LabelCallsAsLoggedCount;
        private Button ButtonCallsAsLoggedExport;
        private List<CallAsLogged> CallsAsLogged;
        private List<CallAsLogged> CallsAsLoggedShown;
        private CheckBox CheckBoxCallsAsLoggedVaried;
        private string CallsAsLoggedSession;

        private const int EM_SETCUEBANNER = 0x1501;

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        /// <summary>
        /// Handle button click: list the calls as logged in their own tab.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void ButtonCallsAsLogged_Click(object sender, EventArgs e)
        {
            if (Busy || PrintManager == null || BackgroundWorkerCallsAsLogged.IsBusy)
            {
                return;
            }

            CreateCallsAsLogged();
        }

        /// <summary>
        /// Start the background worker that collects the calls as logged.
        /// </summary>
        private void CreateCallsAsLogged()
        {
            // before analysis it covers the logs that are included
            if (!AnalysisStarted)
            {
                ContestLogs = IncludedLogs();
            }

            CallsAsLoggedSession = Session.ToString();

            BackgroundWorkerCallsAsLogged.RunWorkerAsync();
        }

        /// <summary>
        /// Collect every call in the logs, what the other stations logged for it and
        /// how many times (PrintManager.CollectCallsAsLogged).
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BackgroundWorkerCallsAsLogged_DoWork(object sender, DoWorkEventArgs e)
        {
            UpdateLabel("Listing the calls as logged");
            e.Result = PrintManager.CollectCallsAsLogged(ContestLogs);
        }

        private void BackgroundWorkerCallsAsLogged_ProgressChanged(object sender, ProgressChangedEventArgs e)
        {

        }

        /// <summary>
        /// Show the list in the Calls as logged tab, adding the tab the first time.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void BackgroundWorkerCallsAsLogged_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            if (e.Error != null)
            {
                UpdateLabel("Calls as logged failed. " + e.Error.Message);
                return;
            }

            CallsAsLogged = (List<CallAsLogged>)e.Result;

            if (TabPageCallsAsLogged == null)
            {
                CreateCallsAsLoggedPage();
            }

            bool hqp = ActiveContest != ContestName.CW_OPEN;
            LabelCallsAsLoggedSubtitle.Text = (hqp ? "The locations" : "The names") + " other stations logged for each call, and how many times. "
                + "Every QSO counts, dupes and rejected QSOs included.";
            ListViewCallsAsLogged.Columns[2].Text = hqp ? "Locations" : "Names";
            CheckBoxCallsAsLoggedVaried.Text = hqp ? "Only calls with more than one location" : "Only calls with more than one name";

            if (!TabControlMain.Controls.Contains(TabPageCallsAsLogged))
            {
                TabControlMain.Controls.Add(TabPageCallsAsLogged);
            }

            FillCallsAsLogged();
            TabControlMain.SelectTab(TabPageCallsAsLogged);
            UpdateLabel("Calls as logged lists " + CallsAsLogged.Count.ToString("N0") + " calls");
        }

        /// <summary>
        /// Build the Calls as logged tab: a heading, a search box, the Export
        /// spreadsheet button and the list. It is made in code, the first time it is
        /// needed, so it is sized for the current display.
        /// </summary>
        private void CreateCallsAsLoggedPage()
        {
            TabPageCallsAsLogged = new ViewPage { Text = "Calls as logged" };

            ListViewCallsAsLogged = new ListView
            {
                BorderStyle = BorderStyle.None,
                Dock = DockStyle.Fill,
                FullRowSelect = true,
                HideSelection = false,
                ShowItemToolTips = true,
                View = View.Details,
                UseCompatibleStateImageBehavior = false
            };
            ListViewCallsAsLogged.Columns.Add("Call", LogicalToDeviceUnits(160));
            ListViewCallsAsLogged.Columns.Add("Total", LogicalToDeviceUnits(90), HorizontalAlignment.Right);
            ListViewCallsAsLogged.Columns.Add("Locations", LogicalToDeviceUnits(360));
            ListViewCallsAsLogged.Columns.Add("Logs", LogicalToDeviceUnits(400));
            Theme.UseExplorerStyle(ListViewCallsAsLogged);
            ListViewColumnSorter.Attach(ListViewCallsAsLogged);
            ListViewCallsAsLogged.Resize += (s, args) => FillLastColumn(ListViewCallsAsLogged);

            TableLayoutPanel header = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 4,
                Padding = ScaledPadding(12, 12, 12, 8),
                BackColor = Color.White
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            Label title = new Label
            {
                AutoSize = true,
                Text = "Calls as logged",
                Font = Theme.ControlFont(Font, "Segoe UI Semibold", 16f),
                ForeColor = Theme.Text,
                Margin = new Padding(0)
            };
            LabelCallsAsLoggedSubtitle = new Label
            {
                AutoSize = true,
                ForeColor = Theme.TextSecondary,
                Margin = ScaledPadding(1, 2, 0, 10)
            };
            TextBoxCallsAsLoggedSearch = new TextBox
            {
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Margin = ScaledPadding(0, 0, 12, 0)
            };
            TextBoxCallsAsLoggedSearch.TextChanged += (s, args) => FillCallsAsLogged();
            TextBoxCallsAsLoggedSearch.HandleCreated += (s, args) =>
                SendMessage(TextBoxCallsAsLoggedSearch.Handle, EM_SETCUEBANNER, (IntPtr)1, "Search calls or values");
            ButtonCallsAsLoggedExport = new Button
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                MinimumSize = new Size(0, LogicalToDeviceUnits(30)),
                Padding = ScaledPadding(8, 0, 8, 0),
                Margin = new Padding(0),
                Text = "Export spreadsheet",
                UseVisualStyleBackColor = false
            };
            ButtonCallsAsLoggedExport.FlatAppearance.BorderColor = Theme.ControlBorder;
            ButtonCallsAsLoggedExport.Click += ButtonCallsAsLoggedExport_Click;
            LabelCallsAsLoggedCount = new Label
            {
                AutoSize = true,
                ForeColor = Theme.TextMuted,
                Margin = ScaledPadding(1, 6, 0, 0)
            };

            CheckBoxCallsAsLoggedVaried = new CheckBox
            {
                AutoSize = true,
                Anchor = AnchorStyles.Right,
                ForeColor = Theme.Text,
                Margin = ScaledPadding(0, 6, 0, 0)
            };
            CheckBoxCallsAsLoggedVaried.CheckedChanged += (s, args) => FillCallsAsLogged();

            header.Controls.Add(title, 0, 0);
            header.SetColumnSpan(title, 2);
            header.Controls.Add(LabelCallsAsLoggedSubtitle, 0, 1);
            header.SetColumnSpan(LabelCallsAsLoggedSubtitle, 2);
            header.Controls.Add(TextBoxCallsAsLoggedSearch, 0, 2);
            header.Controls.Add(ButtonCallsAsLoggedExport, 1, 2);
            header.Controls.Add(LabelCallsAsLoggedCount, 0, 3);
            header.Controls.Add(CheckBoxCallsAsLoggedVaried, 1, 3);

            // the list fills what the header leaves
            TabPageCallsAsLogged.Controls.Add(ListViewCallsAsLogged);
            TabPageCallsAsLogged.Controls.Add(header);
        }

        /// <summary>
        /// Fill the list with the calls whose call or any value contains the search
        /// text, ignoring case.
        /// </summary>
        private void FillCallsAsLogged()
        {
            if (CallsAsLogged == null || ListViewCallsAsLogged == null)
            {
                return;
            }

            string find = TextBoxCallsAsLoggedSearch.Text.Trim();
            bool varied = CheckBoxCallsAsLoggedVaried.Checked;
            List<ListViewItem> items = new List<ListViewItem>();
            CallsAsLoggedShown = new List<CallAsLogged>();

            foreach (CallAsLogged callAsLogged in CallsAsLogged)
            {
                // the location variation list: only calls logged with more than one value
                if (varied && callAsLogged.Values.Count < 2)
                {
                    continue;
                }

                if (find.Length > 0
                    && callAsLogged.Call.IndexOf(find, StringComparison.OrdinalIgnoreCase) < 0
                    && !callAsLogged.Values.Any(v => (v.Value ?? "").IndexOf(find, StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    continue;
                }

                string values = string.Join(", ", callAsLogged.Values.Select(v =>
                    ValueText(v.Value) + " (" + v.Count.ToString("N0") + ")"));
                string logs = string.Join("; ", callAsLogged.Values.Select(v =>
                    ValueText(v.Value) + ": " + string.Join(", ", v.Logs)));

                items.Add(new ListViewItem(new[] { callAsLogged.Call, callAsLogged.Total.ToString("N0"), values, logs }) { Tag = callAsLogged });
                CallsAsLoggedShown.Add(callAsLogged);
            }

            ListViewCallsAsLogged.BeginUpdate();
            ListViewCallsAsLogged.Items.Clear();
            ListViewCallsAsLogged.Items.AddRange(items.ToArray());
            ListViewCallsAsLogged.EndUpdate();
            FillLastColumn(ListViewCallsAsLogged);

            LabelCallsAsLoggedCount.Text = items.Count.ToString("N0") + " of " + CallsAsLogged.Count.ToString("N0") + " calls";
            ButtonCallsAsLoggedExport.Enabled = items.Count > 0;
        }

        private static string ValueText(string value)
        {
            return string.IsNullOrEmpty(value) ? "(blank)" : value;
        }

        /// <summary>
        /// Save the calls listed (after the search and the check box) as a workbook, in
        /// the Report folder unless another name or folder is chosen. With the check
        /// box ticked the suggested name ends in "- more than one location" (or name).
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void ButtonCallsAsLoggedExport_Click(object sender, EventArgs e)
        {
            if (CallsAsLoggedShown == null || CallsAsLoggedShown.Count == 0)
            {
                return;
            }

            string fileName = PrintManager.CallsAsLoggedFileName(CallsAsLoggedSession);

            if (CheckBoxCallsAsLoggedVaried.Checked)
            {
                fileName = Path.GetFileNameWithoutExtension(fileName)
                    + (ActiveContest == ContestName.CW_OPEN ? " - more than one name" : " - more than one location") + ".xlsx";
            }

            using (SaveFileDialog dialog = new SaveFileDialog
            {
                Title = "Export Calls as logged",
                Filter = "Excel workbook (*.xlsx)|*.xlsx",
                DefaultExt = "xlsx",
                AddExtension = true,
                OverwritePrompt = true,
                InitialDirectory = Directory.Exists(ReportFolder) ? ReportFolder : null,
                FileName = fileName
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    PrintManager.WriteCallsAsLogged(dialog.FileName, CallsAsLoggedShown);
                    UpdateLabel("Calls as logged is in " + dialog.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Unable to export Calls as logged", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        /// <summary>
        /// A padding given in 96 DPI pixels, for this window's display.
        /// </summary>
        private Padding ScaledPadding(int left, int top, int right, int bottom)
        {
            return new Padding(LogicalToDeviceUnits(left), LogicalToDeviceUnits(top), LogicalToDeviceUnits(right), LogicalToDeviceUnits(bottom));
        }

        /// <summary>
        /// Close the tab when the logs are cleared or reloaded: its list would be out of date.
        /// </summary>
        private void CloseCallsAsLogged()
        {
            CallsAsLogged = null;
            CallsAsLoggedShown = null;

            if (TabPageCallsAsLogged != null && TabControlMain.Controls.Contains(TabPageCallsAsLogged))
            {
                TabControlMain.Controls.Remove(TabPageCallsAsLogged);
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
        /// Open the logs of the call signs entered, read only, side by side; with
        /// one call sign, just its log. Each opens with Find set to the other call,
        /// so its first QSO with that station is selected. Needs the logs loaded,
        /// not analyzed.
        /// </summary>
        private void ButtonOpenLogs_Click(object sender, EventArgs e)
        {
            string call1 = TextBoxLog1.Text.Trim();
            string call2 = TextBoxLog2.Text.Trim();

            if (!LogEntries.Any(l => l.Log != null))
            {
                MessageBox.Show("You must load the logs before you can open them.", "Missing Log Files", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (call1.Length == 0 && call2.Length == 0)
            {
                MessageBox.Show("Enter at least one call sign to open its log.", "Missing Call Sign", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // each call's log(s), with the other call to find in them
            List<(LogEntry entry, string find)> toOpen = new List<(LogEntry, string)>();
            List<string> notFound = new List<string>();

            foreach ((string call, string other) in new[] { (call1, call2), (call2, call1) })
            {
                if (call.Length == 0)
                {
                    continue;
                }

                List<LogEntry> entries = LogEntriesFor(call);
                if (entries.Count == 0)
                {
                    notFound.Add(call);
                }

                foreach (LogEntry entry in entries.Where(x => !toOpen.Any(t => t.entry == x)))
                {
                    toOpen.Add((entry, other.Length == 0 ? null : other));
                }
            }

            if (notFound.Count > 0)
            {
                MessageBox.Show("No log was loaded for " + string.Join(" or ", notFound) + ".", "Unable to find log", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            // side by side on the screen the window is on, or one centered on it
            Rectangle area = Screen.FromControl(this).WorkingArea;
            int width = toOpen.Count > 1 ? area.Width / toOpen.Count : 0;

            for (int i = 0; i < toOpen.Count; i++)
            {
                LogEntry entry = toOpen[i].entry;
                string path = LogFileToShow(entry);
                LogEditorForm view;

                try
                {
                    view = LogEditorForm.ReadOnlyView(entry.FileName, path,
                        "Read only: the log as it was loaded, from " + path + ".", toOpen[i].find);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    MessageBox.Show(ex.Message, "Unable to open the log", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    continue;
                }

                view.StartPosition = FormStartPosition.Manual;
                if (width > 0)
                {
                    view.Bounds = new Rectangle(area.Left + i * width, area.Top, width, area.Height);
                }
                else
                {
                    view.Location = new Point(
                        Math.Max(area.Left, Left + (Width - view.Width) / 2),
                        Math.Max(area.Top, Top + (Height - view.Height) / 2));
                }

                view.Show(this);
            }
        }

        /// <summary>
        /// The loaded logs for a call: the one whose CALLSIGN: line is the call as
        /// typed (WD6T/KH6), otherwise every log the call owns (WD6T's two logs).
        /// </summary>
        private List<LogEntry> LogEntriesFor(string call)
        {
            List<LogEntry> loaded = LogEntries.Where(l => l.Log != null).OrderBy(l => l.FileName, StringComparer.OrdinalIgnoreCase).ToList();

            List<LogEntry> exact = loaded.Where(l => string.Equals(l.Log.LogHeader?.CallSignAsSent, call, StringComparison.OrdinalIgnoreCase)).ToList();

            return exact.Count > 0
                ? exact
                : loaded.Where(l => string.Equals(l.Log.LogOwner, call, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        /// <summary>
        /// The file a log was loaded from: the corrected copy or the original.
        /// </summary>
        private string LogFileToShow(LogEntry entry)
        {
            string corrected = CorrectedFolder == null ? null : Path.Combine(CorrectedFolder, entry.FileName);
            return entry.FromCorrected && corrected != null && File.Exists(corrected) ? corrected : entry.File.FullName;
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
                Group = ListViewCompare.Groups[group],
                Tag = qso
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
