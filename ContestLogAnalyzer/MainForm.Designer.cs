namespace W6OP.ContestLogAnalyzer
{
    partial class MainForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.LogFolderBrowserDialog = new System.Windows.Forms.FolderBrowserDialog();
            this.BackgroundWorkerLoadLogs = new System.ComponentModel.BackgroundWorker();
            this.BackgroundWorkerScoreLogs = new System.ComponentModel.BackgroundWorker();
            this.BackgroundWorkerAnalyzeLogs = new System.ComponentModel.BackgroundWorker();
            this.BackgroundWorkerCallsAsLogged = new System.ComponentModel.BackgroundWorker();
            this.OpenCSVFileDialog = new System.Windows.Forms.OpenFileDialog();
            this.OpenHawaiiCallFileDialog = new System.Windows.Forms.OpenFileDialog();
            this.ToolTipMain = new System.Windows.Forms.ToolTip(this.components);
            this.StatusStripMain = new System.Windows.Forms.StatusStrip();
            this.LabelProgress = new System.Windows.Forms.ToolStripStatusLabel();
            this.ProgressBarLoad = new System.Windows.Forms.ToolStripProgressBar();
            this.TableLayoutRoot = new System.Windows.Forms.TableLayoutPanel();
            this.TableLayoutTop = new System.Windows.Forms.TableLayoutPanel();
            this.DropZoneFolder = new W6OP.ContestLogAnalyzer.DropZone();
            this.TableLayoutDetails = new System.Windows.Forms.TableLayoutPanel();
            this.LabelDetailsTitle = new System.Windows.Forms.Label();
            this.LabelDetailsSubtitle = new System.Windows.Forms.Label();
            this.FactContest = new W6OP.ContestLogAnalyzer.FactView();
            this.FactSession = new W6OP.ContestLogAnalyzer.FactView();
            this.FactYear = new W6OP.ContestLogAnalyzer.FactView();
            this.FactFolder = new W6OP.ContestLogAnalyzer.FactView();
            this.FactOutput = new W6OP.ContestLogAnalyzer.FactView();
            this.PanelDetailsSeparator = new System.Windows.Forms.Panel();
            this.FactLogs = new W6OP.ContestLogAnalyzer.FactView();
            this.FactQsos = new W6OP.ContestLogAnalyzer.FactView();
            this.FactStatus = new W6OP.ContestLogAnalyzer.FactView();
            this.LabelRule = new System.Windows.Forms.Label();
            this.BannerBlocked = new W6OP.ContestLogAnalyzer.NoticeBanner();
            this.TableLayoutWorkflow = new System.Windows.Forms.TableLayoutPanel();
            this.FlowSteps = new System.Windows.Forms.FlowLayoutPanel();
            this.ButtonLoadLogs = new W6OP.ContestLogAnalyzer.StepButton();
            this.ButtonReloadLogs = new W6OP.ContestLogAnalyzer.IconButton();
            this.LabelArrow1 = new System.Windows.Forms.Label();
            this.ButtonStartAnalysis = new W6OP.ContestLogAnalyzer.StepButton();
            this.LabelArrow2 = new System.Windows.Forms.Label();
            this.ButtonScoreLogs = new W6OP.ContestLogAnalyzer.StepButton();
            this.FlowTools = new System.Windows.Forms.FlowLayoutPanel();
            this.FlowToolButtons = new System.Windows.Forms.FlowLayoutPanel();
            this.LabelTools = new System.Windows.Forms.Label();
            this.ButtonQrzLogon = new System.Windows.Forms.Button();
            this.ButtonCallsAsLogged = new System.Windows.Forms.Button();
            this.ButtonCallLookup = new System.Windows.Forms.Button();
            this.TabControlMain = new W6OP.ContestLogAnalyzer.PageView();
            this.TabPageLogStatus = new W6OP.ContestLogAnalyzer.ViewPage();
            this.ListViewLoad = new W6OP.ContestLogAnalyzer.CheckListView();
            this.columnHeaderInclude = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader1 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader7 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.LabelEmpty = new System.Windows.Forms.Label();
            this.TabPageAnalysis = new W6OP.ContestLogAnalyzer.ViewPage();
            this.ListViewAnalysis = new System.Windows.Forms.ListView();
            this.columnHeader2 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader6 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader13 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.TabPageScoring = new W6OP.ContestLogAnalyzer.ViewPage();
            this.ListViewScore = new System.Windows.Forms.ListView();
            this.columnHeader3 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader4 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader5 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader8 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader11 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader12 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader9 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader10 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.TabPageCompare = new W6OP.ContestLogAnalyzer.ViewPage();
            this.ListViewCompare = new System.Windows.Forms.ListView();
            this.columnHeader15 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader16 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader17 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader18 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader19 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader20 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader21 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader22 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader23 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.FlowCompareBar = new System.Windows.Forms.FlowLayoutPanel();
            this.LabelLog1 = new System.Windows.Forms.Label();
            this.TextBoxLog1 = new System.Windows.Forms.TextBox();
            this.LabelLog2 = new System.Windows.Forms.Label();
            this.TextBoxLog2 = new System.Windows.Forms.TextBox();
            this.ButtonCompareLogs = new System.Windows.Forms.Button();
            this.ButtonOpenLogs = new System.Windows.Forms.Button();
            this.TabPageSearchLogs = new W6OP.ContestLogAnalyzer.ViewPage();
            this.ListViewLogSearch = new System.Windows.Forms.ListView();
            this.columnHeader14 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader24 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader25 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader26 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader27 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.columnHeader28 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.FlowSearchBar = new System.Windows.Forms.FlowLayoutPanel();
            this.LabelSearchCall = new System.Windows.Forms.Label();
            this.textBoxLogSearch = new System.Windows.Forms.TextBox();
            this.buttonLogSearch = new System.Windows.Forms.Button();
            this.StatusStripMain.SuspendLayout();
            this.TableLayoutRoot.SuspendLayout();
            this.TableLayoutTop.SuspendLayout();
            this.TableLayoutDetails.SuspendLayout();
            this.TableLayoutWorkflow.SuspendLayout();
            this.FlowSteps.SuspendLayout();
            this.FlowTools.SuspendLayout();
            this.FlowToolButtons.SuspendLayout();
            this.TabControlMain.SuspendLayout();
            this.TabPageLogStatus.SuspendLayout();
            this.TabPageAnalysis.SuspendLayout();
            this.TabPageScoring.SuspendLayout();
            this.TabPageCompare.SuspendLayout();
            this.FlowCompareBar.SuspendLayout();
            this.TabPageSearchLogs.SuspendLayout();
            this.FlowSearchBar.SuspendLayout();
            this.SuspendLayout();
            //
            // LogFolderBrowserDialog
            //
            this.LogFolderBrowserDialog.Description = "Choose the folder that holds the contest logs (.log files).";
            this.LogFolderBrowserDialog.ShowNewFolderButton = false;
            //
            // BackgroundWorkerLoadLogs
            //
            this.BackgroundWorkerLoadLogs.WorkerSupportsCancellation = true;
            this.BackgroundWorkerLoadLogs.DoWork += new System.ComponentModel.DoWorkEventHandler(this.BackgroundWorkerLoadLogs_DoWork);
            this.BackgroundWorkerLoadLogs.RunWorkerCompleted += new System.ComponentModel.RunWorkerCompletedEventHandler(this.BackgroundWorkerLoadLogs_RunWorkerCompleted);
            //
            // BackgroundWorkerScoreLogs
            //
            this.BackgroundWorkerScoreLogs.WorkerSupportsCancellation = true;
            this.BackgroundWorkerScoreLogs.DoWork += new System.ComponentModel.DoWorkEventHandler(this.BackgroundWorkerScoreLogs_DoWork);
            this.BackgroundWorkerScoreLogs.RunWorkerCompleted += new System.ComponentModel.RunWorkerCompletedEventHandler(this.BackgroundWorkerScoreLogs_RunWorkerCompleted);
            //
            // BackgroundWorkerAnalyzeLogs
            //
            this.BackgroundWorkerAnalyzeLogs.WorkerSupportsCancellation = true;
            this.BackgroundWorkerAnalyzeLogs.DoWork += new System.ComponentModel.DoWorkEventHandler(this.BackgroundWorkerAnalyzeLogs_DoWork);
            this.BackgroundWorkerAnalyzeLogs.RunWorkerCompleted += new System.ComponentModel.RunWorkerCompletedEventHandler(this.BackgroundWorkerAnalyzeLogs_RunWorkerCompleted);
            //
            // BackgroundWorkerCallsAsLogged
            //
            this.BackgroundWorkerCallsAsLogged.WorkerReportsProgress = true;
            this.BackgroundWorkerCallsAsLogged.WorkerSupportsCancellation = true;
            this.BackgroundWorkerCallsAsLogged.DoWork += new System.ComponentModel.DoWorkEventHandler(this.BackgroundWorkerCallsAsLogged_DoWork);
            this.BackgroundWorkerCallsAsLogged.ProgressChanged += new System.ComponentModel.ProgressChangedEventHandler(this.BackgroundWorkerCallsAsLogged_ProgressChanged);
            this.BackgroundWorkerCallsAsLogged.RunWorkerCompleted += new System.ComponentModel.RunWorkerCompletedEventHandler(this.BackgroundWorkerCallsAsLogged_RunWorkerCompleted);
            //
            // OpenCSVFileDialog
            //
            this.OpenCSVFileDialog.FileName = "BadGoodCalls.csv";
            this.OpenCSVFileDialog.Filter = "CSV File|*.csv";
            this.OpenCSVFileDialog.SupportMultiDottedExtensions = true;
            this.OpenCSVFileDialog.Title = "Load Bad Call List";
            //
            // OpenHawaiiCallFileDialog
            //
            this.OpenHawaiiCallFileDialog.Filter = "CSV File|*.csv";
            this.OpenHawaiiCallFileDialog.Title = "Load Hawaii Call File";
            //
            // StatusStripMain
            //
            this.StatusStripMain.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(251)))), ((int)(((byte)(251)))), ((int)(((byte)(251)))));
            this.StatusStripMain.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.LabelProgress,
            this.ProgressBarLoad});
            this.StatusStripMain.Location = new System.Drawing.Point(0, 756);
            this.StatusStripMain.Name = "StatusStripMain";
            this.StatusStripMain.Padding = new System.Windows.Forms.Padding(14, 0, 14, 0);
            this.StatusStripMain.Size = new System.Drawing.Size(1120, 24);
            this.StatusStripMain.TabIndex = 1;
            //
            // LabelProgress
            //
            this.LabelProgress.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(74)))), ((int)(((byte)(74)))), ((int)(((byte)(74)))));
            this.LabelProgress.Name = "LabelProgress";
            this.LabelProgress.Size = new System.Drawing.Size(853, 19);
            this.LabelProgress.Spring = true;
            this.LabelProgress.Text = "Ready. Drop a folder of logs to begin.";
            this.LabelProgress.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // ProgressBarLoad
            //
            this.ProgressBarLoad.AutoSize = false;
            this.ProgressBarLoad.Name = "ProgressBarLoad";
            this.ProgressBarLoad.Size = new System.Drawing.Size(220, 12);
            this.ProgressBarLoad.Step = 1;
            this.ProgressBarLoad.Visible = false;
            //
            // TableLayoutRoot
            //
            this.TableLayoutRoot.ColumnCount = 1;
            this.TableLayoutRoot.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.TableLayoutRoot.Controls.Add(this.TableLayoutTop, 0, 0);
            this.TableLayoutRoot.Controls.Add(this.BannerBlocked, 0, 1);
            this.TableLayoutRoot.Controls.Add(this.TableLayoutWorkflow, 0, 2);
            this.TableLayoutRoot.Controls.Add(this.TabControlMain, 0, 3);
            this.TableLayoutRoot.Dock = System.Windows.Forms.DockStyle.Fill;
            this.TableLayoutRoot.Location = new System.Drawing.Point(0, 0);
            this.TableLayoutRoot.Name = "TableLayoutRoot";
            this.TableLayoutRoot.Padding = new System.Windows.Forms.Padding(20, 14, 20, 14);
            this.TableLayoutRoot.RowCount = 4;
            this.TableLayoutRoot.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.TableLayoutRoot.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.TableLayoutRoot.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.TableLayoutRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.TableLayoutRoot.Size = new System.Drawing.Size(1120, 756);
            this.TableLayoutRoot.TabIndex = 0;
            //
            // TableLayoutTop
            //
            this.TableLayoutTop.AutoSize = true;
            this.TableLayoutTop.ColumnCount = 2;
            this.TableLayoutTop.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 266F));
            this.TableLayoutTop.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.TableLayoutTop.Controls.Add(this.DropZoneFolder, 0, 0);
            this.TableLayoutTop.Controls.Add(this.TableLayoutDetails, 1, 0);
            this.TableLayoutTop.Dock = System.Windows.Forms.DockStyle.Fill;
            this.TableLayoutTop.Location = new System.Drawing.Point(20, 14);
            this.TableLayoutTop.Margin = new System.Windows.Forms.Padding(0, 0, 0, 14);
            this.TableLayoutTop.Name = "TableLayoutTop";
            this.TableLayoutTop.RowCount = 1;
            this.TableLayoutTop.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.TableLayoutTop.Size = new System.Drawing.Size(1080, 170);
            this.TableLayoutTop.TabIndex = 0;
            //
            // DropZoneFolder
            //
            this.DropZoneFolder.Dock = System.Windows.Forms.DockStyle.Fill;
            this.DropZoneFolder.Location = new System.Drawing.Point(0, 0);
            this.DropZoneFolder.Margin = new System.Windows.Forms.Padding(0, 0, 16, 0);
            this.DropZoneFolder.MinimumSize = new System.Drawing.Size(200, 150);
            this.DropZoneFolder.Name = "DropZoneFolder";
            this.DropZoneFolder.Size = new System.Drawing.Size(250, 170);
            this.DropZoneFolder.TabIndex = 0;
            this.DropZoneFolder.FolderDropped += new System.EventHandler<string>(this.DropZoneFolder_FolderDropped);
            this.DropZoneFolder.BrowseRequested += new System.EventHandler(this.DropZoneFolder_BrowseRequested);
            //
            // TableLayoutDetails
            //
            this.TableLayoutDetails.AutoSize = true;
            this.TableLayoutDetails.BackColor = System.Drawing.Color.White;
            this.TableLayoutDetails.ColumnCount = 4;
            this.TableLayoutDetails.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.TableLayoutDetails.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.TableLayoutDetails.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.TableLayoutDetails.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.TableLayoutDetails.Controls.Add(this.LabelDetailsTitle, 0, 0);
            this.TableLayoutDetails.Controls.Add(this.LabelDetailsSubtitle, 2, 0);
            this.TableLayoutDetails.Controls.Add(this.FactContest, 0, 1);
            this.TableLayoutDetails.Controls.Add(this.FactSession, 1, 1);
            this.TableLayoutDetails.Controls.Add(this.FactYear, 2, 1);
            this.TableLayoutDetails.Controls.Add(this.FactFolder, 3, 1);
            this.TableLayoutDetails.Controls.Add(this.PanelDetailsSeparator, 0, 2);
            this.TableLayoutDetails.Controls.Add(this.FactLogs, 0, 3);
            this.TableLayoutDetails.Controls.Add(this.FactQsos, 1, 3);
            this.TableLayoutDetails.Controls.Add(this.FactStatus, 2, 3);
            this.TableLayoutDetails.Controls.Add(this.FactOutput, 3, 3);
            this.TableLayoutDetails.Controls.Add(this.LabelRule, 0, 4);
            this.TableLayoutDetails.Dock = System.Windows.Forms.DockStyle.Fill;
            this.TableLayoutDetails.Location = new System.Drawing.Point(266, 0);
            this.TableLayoutDetails.Margin = new System.Windows.Forms.Padding(0);
            this.TableLayoutDetails.Name = "TableLayoutDetails";
            this.TableLayoutDetails.Padding = new System.Windows.Forms.Padding(18, 12, 18, 14);
            this.TableLayoutDetails.RowCount = 5;
            this.TableLayoutDetails.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.TableLayoutDetails.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.TableLayoutDetails.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.TableLayoutDetails.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.TableLayoutDetails.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.TableLayoutDetails.Size = new System.Drawing.Size(814, 170);
            this.TableLayoutDetails.TabIndex = 1;
            this.TableLayoutDetails.Paint += new System.Windows.Forms.PaintEventHandler(this.CardBorder_Paint);
            //
            // LabelDetailsTitle
            //
            this.LabelDetailsTitle.AutoSize = true;
            this.TableLayoutDetails.SetColumnSpan(this.LabelDetailsTitle, 2);
            this.LabelDetailsTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 10F);
            this.LabelDetailsTitle.Location = new System.Drawing.Point(18, 12);
            this.LabelDetailsTitle.Margin = new System.Windows.Forms.Padding(0, 0, 0, 8);
            this.LabelDetailsTitle.Name = "LabelDetailsTitle";
            this.LabelDetailsTitle.Size = new System.Drawing.Size(104, 19);
            this.LabelDetailsTitle.TabIndex = 0;
            this.LabelDetailsTitle.Text = "Contest details";
            //
            // LabelDetailsSubtitle
            //
            this.LabelDetailsSubtitle.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.LabelDetailsSubtitle.AutoSize = true;
            this.TableLayoutDetails.SetColumnSpan(this.LabelDetailsSubtitle, 2);
            this.LabelDetailsSubtitle.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.LabelDetailsSubtitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(92)))), ((int)(((byte)(92)))), ((int)(((byte)(92)))));
            this.LabelDetailsSubtitle.Location = new System.Drawing.Point(587, 14);
            this.LabelDetailsSubtitle.Margin = new System.Windows.Forms.Padding(0, 0, 0, 8);
            this.LabelDetailsSubtitle.Name = "LabelDetailsSubtitle";
            this.LabelDetailsSubtitle.Size = new System.Drawing.Size(209, 13);
            this.LabelDetailsSubtitle.TabIndex = 1;
            this.LabelDetailsSubtitle.Text = "Detected from log headers and QSO times";
            this.LabelDetailsSubtitle.Visible = false;
            //
            // FactContest
            //
            this.FactContest.Caption = "Contest";
            this.FactContest.Dock = System.Windows.Forms.DockStyle.Fill;
            this.FactContest.Margin = new System.Windows.Forms.Padding(0, 0, 16, 0);
            this.FactContest.Name = "FactContest";
            this.FactContest.Size = new System.Drawing.Size(178, 36);
            this.FactContest.TabIndex = 2;
            this.FactContest.Value = "Not determined";
            //
            // FactSession
            //
            this.FactSession.Caption = "Session";
            this.FactSession.Dock = System.Windows.Forms.DockStyle.Fill;
            this.FactSession.Margin = new System.Windows.Forms.Padding(0, 0, 16, 0);
            this.FactSession.Name = "FactSession";
            this.FactSession.Size = new System.Drawing.Size(178, 36);
            this.FactSession.TabIndex = 3;
            this.FactSession.Value = "Not determined";
            //
            // FactYear
            //
            this.FactYear.Caption = "Year";
            this.FactYear.Dock = System.Windows.Forms.DockStyle.Fill;
            this.FactYear.Margin = new System.Windows.Forms.Padding(0, 0, 16, 0);
            this.FactYear.Name = "FactYear";
            this.FactYear.Size = new System.Drawing.Size(178, 36);
            this.FactYear.TabIndex = 4;
            this.FactYear.Value = "Not determined";
            //
            // FactFolder
            //
            this.FactFolder.Caption = "Log folder";
            this.FactFolder.Dock = System.Windows.Forms.DockStyle.Fill;
            this.FactFolder.Margin = new System.Windows.Forms.Padding(0);
            this.FactFolder.Name = "FactFolder";
            this.FactFolder.PathEllipsis = true;
            this.FactFolder.Size = new System.Drawing.Size(178, 36);
            this.FactFolder.TabIndex = 5;
            this.FactFolder.Value = "Not selected";
            //
            // FactOutput
            //
            this.FactOutput.AccessibleName = "Output folder";
            this.FactOutput.AccessibleRole = System.Windows.Forms.AccessibleRole.PushButton;
            this.FactOutput.Caption = "Output folder";
            this.FactOutput.Cursor = System.Windows.Forms.Cursors.Hand;
            this.FactOutput.Dock = System.Windows.Forms.DockStyle.Fill;
            this.FactOutput.Margin = new System.Windows.Forms.Padding(0);
            this.FactOutput.Name = "FactOutput";
            this.FactOutput.PathEllipsis = true;
            this.FactOutput.Size = new System.Drawing.Size(178, 36);
            this.FactOutput.TabIndex = 10;
            this.FactOutput.Value = "Asked for on first load";
            this.FactOutput.Click += new System.EventHandler(this.FactOutput_Click);
            //
            // PanelDetailsSeparator
            //
            this.PanelDetailsSeparator.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.PanelDetailsSeparator.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(235)))), ((int)(((byte)(235)))), ((int)(((byte)(235)))));
            this.TableLayoutDetails.SetColumnSpan(this.PanelDetailsSeparator, 4);
            this.PanelDetailsSeparator.Margin = new System.Windows.Forms.Padding(0, 12, 0, 12);
            this.PanelDetailsSeparator.Name = "PanelDetailsSeparator";
            this.PanelDetailsSeparator.Size = new System.Drawing.Size(778, 1);
            this.PanelDetailsSeparator.TabIndex = 6;
            //
            // FactLogs
            //
            this.FactLogs.Caption = "Logs";
            this.FactLogs.Dock = System.Windows.Forms.DockStyle.Fill;
            this.FactLogs.Margin = new System.Windows.Forms.Padding(0, 0, 16, 0);
            this.FactLogs.Name = "FactLogs";
            this.FactLogs.Size = new System.Drawing.Size(178, 36);
            this.FactLogs.TabIndex = 7;
            this.FactLogs.Value = "—";
            //
            // FactQsos
            //
            this.FactQsos.Caption = "QSOs";
            this.FactQsos.Dock = System.Windows.Forms.DockStyle.Fill;
            this.FactQsos.Margin = new System.Windows.Forms.Padding(0, 0, 16, 0);
            this.FactQsos.Name = "FactQsos";
            this.FactQsos.Size = new System.Drawing.Size(178, 36);
            this.FactQsos.TabIndex = 8;
            this.FactQsos.Value = "—";
            //
            // FactStatus
            //
            this.FactStatus.Caption = "Status";
            this.FactStatus.Dock = System.Windows.Forms.DockStyle.Fill;
            this.FactStatus.Margin = new System.Windows.Forms.Padding(0, 0, 16, 0);
            this.FactStatus.Name = "FactStatus";
            this.FactStatus.Size = new System.Drawing.Size(178, 36);
            this.FactStatus.TabIndex = 9;
            this.FactStatus.Value = "Not loaded";
            //
            // LabelRule
            //
            this.TableLayoutDetails.SetColumnSpan(this.LabelRule, 4);
            this.LabelRule.AutoSize = true;
            this.LabelRule.MaximumSize = new System.Drawing.Size(778, 0);
            this.LabelRule.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.LabelRule.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(74)))), ((int)(((byte)(74)))), ((int)(((byte)(74)))));
            this.LabelRule.Margin = new System.Windows.Forms.Padding(0, 10, 0, 0);
            this.LabelRule.Name = "LabelRule";
            this.LabelRule.Size = new System.Drawing.Size(778, 13);
            this.LabelRule.TabIndex = 10;
            //
            // BannerBlocked
            //
            this.BannerBlocked.Dock = System.Windows.Forms.DockStyle.Fill;
            this.BannerBlocked.Margin = new System.Windows.Forms.Padding(0, 0, 0, 14);
            this.BannerBlocked.Name = "BannerBlocked";
            this.BannerBlocked.Size = new System.Drawing.Size(1080, 40);
            this.BannerBlocked.TabIndex = 1;
            this.BannerBlocked.Visible = false;
            //
            // TableLayoutWorkflow
            //
            this.TableLayoutWorkflow.AutoSize = true;
            this.TableLayoutWorkflow.ColumnCount = 2;
            this.TableLayoutWorkflow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.TableLayoutWorkflow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.TableLayoutWorkflow.Controls.Add(this.FlowSteps, 0, 0);
            this.TableLayoutWorkflow.Controls.Add(this.FlowTools, 1, 0);
            this.TableLayoutWorkflow.Dock = System.Windows.Forms.DockStyle.Fill;
            this.TableLayoutWorkflow.Margin = new System.Windows.Forms.Padding(0, 0, 0, 14);
            this.TableLayoutWorkflow.Name = "TableLayoutWorkflow";
            this.TableLayoutWorkflow.RowCount = 1;
            this.TableLayoutWorkflow.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.TableLayoutWorkflow.Size = new System.Drawing.Size(1080, 48);
            this.TableLayoutWorkflow.TabIndex = 2;
            //
            // FlowSteps
            //
            this.FlowSteps.AutoSize = true;
            this.FlowSteps.Controls.Add(this.ButtonLoadLogs);
            this.FlowSteps.Controls.Add(this.ButtonReloadLogs);
            this.FlowSteps.Controls.Add(this.LabelArrow1);
            this.FlowSteps.Controls.Add(this.ButtonStartAnalysis);
            this.FlowSteps.Controls.Add(this.LabelArrow2);
            this.FlowSteps.Controls.Add(this.ButtonScoreLogs);
            this.FlowSteps.Dock = System.Windows.Forms.DockStyle.Fill;
            this.FlowSteps.Margin = new System.Windows.Forms.Padding(0);
            this.FlowSteps.Name = "FlowSteps";
            this.FlowSteps.Size = new System.Drawing.Size(700, 48);
            this.FlowSteps.TabIndex = 0;
            this.FlowSteps.WrapContents = false;
            //
            // ButtonLoadLogs
            //
            this.ButtonLoadLogs.AutoSize = true;
            this.ButtonLoadLogs.Margin = new System.Windows.Forms.Padding(0, 0, 4, 0);
            this.ButtonLoadLogs.Name = "ButtonLoadLogs";
            this.ButtonLoadLogs.Number = 1;
            this.ButtonLoadLogs.Size = new System.Drawing.Size(200, 48);
            this.ButtonLoadLogs.State = W6OP.ContestLogAnalyzer.StepState.Current;
            this.ButtonLoadLogs.Subtitle = "Drop or browse for a folder";
            this.ButtonLoadLogs.TabIndex = 0;
            this.ButtonLoadLogs.Title = "Load logs";
            this.ButtonLoadLogs.UseVisualStyleBackColor = true;
            this.ButtonLoadLogs.Click += new System.EventHandler(this.ButtonLoadLogs_Click);
            //
            // ButtonReloadLogs
            //
            this.ButtonReloadLogs.AccessibleDescription = "Load the logs in the same folder again";
            this.ButtonReloadLogs.Enabled = false;
            this.ButtonReloadLogs.Margin = new System.Windows.Forms.Padding(0, 0, 4, 0);
            this.ButtonReloadLogs.Name = "ButtonReloadLogs";
            this.ButtonReloadLogs.Size = new System.Drawing.Size(44, 48);
            this.ButtonReloadLogs.TabIndex = 1;
            this.ButtonReloadLogs.Text = "Reload logs";
            this.ToolTipMain.SetToolTip(this.ButtonReloadLogs, "Reload the logs in the same folder");
            this.ButtonReloadLogs.UseVisualStyleBackColor = true;
            this.ButtonReloadLogs.Click += new System.EventHandler(this.ButtonReloadLogs_Click);
            //
            // LabelArrow1
            //
            this.LabelArrow1.AutoSize = true;
            this.LabelArrow1.Font = new System.Drawing.Font("Segoe UI", 15F);
            this.LabelArrow1.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(138)))), ((int)(((byte)(138)))), ((int)(((byte)(138)))));
            this.LabelArrow1.Margin = new System.Windows.Forms.Padding(0, 8, 4, 0);
            this.LabelArrow1.Name = "LabelArrow1";
            this.LabelArrow1.Size = new System.Drawing.Size(18, 28);
            this.LabelArrow1.TabIndex = 2;
            this.LabelArrow1.Text = "›";
            //
            // ButtonStartAnalysis
            //
            this.ButtonStartAnalysis.AutoSize = true;
            this.ButtonStartAnalysis.Margin = new System.Windows.Forms.Padding(0, 0, 4, 0);
            this.ButtonStartAnalysis.Name = "ButtonStartAnalysis";
            this.ButtonStartAnalysis.Number = 2;
            this.ButtonStartAnalysis.Size = new System.Drawing.Size(200, 48);
            this.ButtonStartAnalysis.State = W6OP.ContestLogAnalyzer.StepState.Locked;
            this.ButtonStartAnalysis.Subtitle = "Match QSOs across all logs";
            this.ButtonStartAnalysis.TabIndex = 3;
            this.ButtonStartAnalysis.Title = "Start log analysis";
            this.ButtonStartAnalysis.UseVisualStyleBackColor = true;
            this.ButtonStartAnalysis.Click += new System.EventHandler(this.ButtonStartAnalysis_Click);
            //
            // LabelArrow2
            //
            this.LabelArrow2.AutoSize = true;
            this.LabelArrow2.Font = new System.Drawing.Font("Segoe UI", 15F);
            this.LabelArrow2.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(138)))), ((int)(((byte)(138)))), ((int)(((byte)(138)))));
            this.LabelArrow2.Margin = new System.Windows.Forms.Padding(0, 8, 4, 0);
            this.LabelArrow2.Name = "LabelArrow2";
            this.LabelArrow2.Size = new System.Drawing.Size(18, 28);
            this.LabelArrow2.TabIndex = 4;
            this.LabelArrow2.Text = "›";
            //
            // ButtonScoreLogs
            //
            this.ButtonScoreLogs.AutoSize = true;
            this.ButtonScoreLogs.Margin = new System.Windows.Forms.Padding(0);
            this.ButtonScoreLogs.Name = "ButtonScoreLogs";
            this.ButtonScoreLogs.Number = 3;
            this.ButtonScoreLogs.Size = new System.Drawing.Size(200, 48);
            this.ButtonScoreLogs.State = W6OP.ContestLogAnalyzer.StepState.Locked;
            this.ButtonScoreLogs.Subtitle = "Total points and multipliers";
            this.ButtonScoreLogs.TabIndex = 5;
            this.ButtonScoreLogs.Title = "Score contest logs";
            this.ButtonScoreLogs.UseVisualStyleBackColor = true;
            this.ButtonScoreLogs.Click += new System.EventHandler(this.ButtonScoreLogs_Click);
            //
            // FlowTools
            //
            this.FlowTools.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.FlowTools.AutoSize = true;
            this.FlowTools.Controls.Add(this.LabelTools);
            this.FlowTools.Controls.Add(this.FlowToolButtons);
            this.FlowTools.Controls.Add(this.ButtonCallLookup);
            this.FlowTools.Margin = new System.Windows.Forms.Padding(16, 0, 0, 0);
            this.FlowTools.Name = "FlowTools";
            this.FlowTools.Size = new System.Drawing.Size(327, 48);
            this.FlowTools.TabIndex = 1;
            this.FlowTools.WrapContents = false;
            //
            // LabelTools
            //
            this.LabelTools.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.LabelTools.AutoSize = true;
            this.LabelTools.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.LabelTools.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(92)))), ((int)(((byte)(92)))), ((int)(((byte)(92)))));
            this.LabelTools.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.LabelTools.Name = "LabelTools";
            this.LabelTools.Size = new System.Drawing.Size(33, 13);
            this.LabelTools.TabIndex = 0;
            this.LabelTools.Text = "Tools";
            //
            // FlowToolButtons
            //
            this.FlowToolButtons.AutoSize = true;
            this.FlowToolButtons.Controls.Add(this.ButtonQrzLogon);
            this.FlowToolButtons.Controls.Add(this.ButtonCallsAsLogged);
            this.FlowToolButtons.FlowDirection = System.Windows.Forms.FlowDirection.TopDown;
            this.FlowToolButtons.Margin = new System.Windows.Forms.Padding(0);
            this.FlowToolButtons.Name = "FlowToolButtons";
            this.FlowToolButtons.Size = new System.Drawing.Size(140, 48);
            this.FlowToolButtons.TabIndex = 1;
            this.FlowToolButtons.WrapContents = false;
            //
            // ButtonQrzLogon
            //
            this.ButtonQrzLogon.BackColor = System.Drawing.Color.White;
            this.ButtonQrzLogon.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(209)))), ((int)(((byte)(209)))), ((int)(((byte)(209)))));
            this.ButtonQrzLogon.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.ButtonQrzLogon.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.ButtonQrzLogon.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
            this.ButtonQrzLogon.Name = "ButtonQrzLogon";
            this.ButtonQrzLogon.Padding = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.ButtonQrzLogon.Size = new System.Drawing.Size(140, 22);
            this.ButtonQrzLogon.TabIndex = 0;
            this.ButtonQrzLogon.Text = "QRZ.com logon…";
            this.ButtonQrzLogon.UseVisualStyleBackColor = false;
            this.ButtonQrzLogon.Click += new System.EventHandler(this.ButtonQrzLogon_Click);
            //
            // ButtonCallsAsLogged
            //
            this.ButtonCallsAsLogged.BackColor = System.Drawing.Color.White;
            this.ButtonCallsAsLogged.Enabled = false;
            this.ButtonCallsAsLogged.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(209)))), ((int)(((byte)(209)))), ((int)(((byte)(209)))));
            this.ButtonCallsAsLogged.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.ButtonCallsAsLogged.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.ButtonCallsAsLogged.Margin = new System.Windows.Forms.Padding(0);
            this.ButtonCallsAsLogged.Name = "ButtonCallsAsLogged";
            this.ButtonCallsAsLogged.Padding = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.ButtonCallsAsLogged.Size = new System.Drawing.Size(140, 22);
            this.ButtonCallsAsLogged.TabIndex = 1;
            this.ButtonCallsAsLogged.Text = "Calls as logged";
            this.ButtonCallsAsLogged.UseVisualStyleBackColor = false;
            this.ButtonCallsAsLogged.Click += new System.EventHandler(this.ButtonCallsAsLogged_Click);
            //
            // ButtonCallLookup
            //
            this.ButtonCallLookup.BackColor = System.Drawing.Color.White;
            this.ButtonCallLookup.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(209)))), ((int)(((byte)(209)))), ((int)(((byte)(209)))));
            this.ButtonCallLookup.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.ButtonCallLookup.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.ButtonCallLookup.Margin = new System.Windows.Forms.Padding(6, 0, 0, 0);
            this.ButtonCallLookup.Name = "ButtonCallLookup";
            this.ButtonCallLookup.Padding = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.ButtonCallLookup.Size = new System.Drawing.Size(140, 22);
            this.ButtonCallLookup.TabIndex = 2;
            this.ButtonCallLookup.Text = "Call lookup…";
            this.ButtonCallLookup.UseVisualStyleBackColor = false;
            this.ButtonCallLookup.Click += new System.EventHandler(this.ButtonCallLookup_Click);
            //
            // TabControlMain
            //
            this.TabControlMain.Controls.Add(this.TabPageLogStatus);
            this.TabControlMain.Controls.Add(this.TabPageAnalysis);
            this.TabControlMain.Controls.Add(this.TabPageScoring);
            this.TabControlMain.Controls.Add(this.TabPageCompare);
            this.TabControlMain.Controls.Add(this.TabPageSearchLogs);
            this.TabControlMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.TabControlMain.Margin = new System.Windows.Forms.Padding(0);
            this.TabControlMain.Name = "TabControlMain";
            this.TabControlMain.Size = new System.Drawing.Size(1080, 400);
            this.TabControlMain.TabIndex = 3;
            //
            // TabPageLogStatus
            //
            this.TabPageLogStatus.Controls.Add(this.LabelEmpty);
            this.TabPageLogStatus.Controls.Add(this.ListViewLoad);
            this.TabPageLogStatus.Name = "TabPageLogStatus";
            this.TabPageLogStatus.TabIndex = 0;
            this.TabPageLogStatus.Text = "Log status";
            //
            // ListViewLoad
            //
            this.ListViewLoad.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.ListViewLoad.CheckBoxes = true;
            this.ListViewLoad.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.columnHeaderInclude,
            this.columnHeader1,
            this.columnHeader7});
            this.ListViewLoad.Dock = System.Windows.Forms.DockStyle.Fill;
            this.ListViewLoad.FullRowSelect = true;
            this.ListViewLoad.HideSelection = false;
            this.ListViewLoad.Name = "ListViewLoad";
            this.ListViewLoad.TabIndex = 0;
            this.ListViewLoad.UseCompatibleStateImageBehavior = false;
            this.ListViewLoad.View = System.Windows.Forms.View.Details;
            this.ListViewLoad.ItemCheck += new System.Windows.Forms.ItemCheckEventHandler(this.ListViewLoad_ItemCheck);
            this.ListViewLoad.ItemChecked += new System.Windows.Forms.ItemCheckedEventHandler(this.ListViewLoad_ItemChecked);
            //
            // columnHeaderInclude
            //
            this.columnHeaderInclude.Text = "Include";
            this.columnHeaderInclude.Width = 64;
            //
            // columnHeader1
            //
            this.columnHeader1.Text = "Log file";
            this.columnHeader1.Width = 200;
            //
            // columnHeader7
            //
            this.columnHeader7.Text = "Status";
            this.columnHeader7.Width = 760;
            //
            // LabelEmpty
            //
            this.LabelEmpty.BackColor = System.Drawing.Color.White;
            this.LabelEmpty.Dock = System.Windows.Forms.DockStyle.Fill;
            this.LabelEmpty.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(92)))), ((int)(((byte)(92)))), ((int)(((byte)(92)))));
            this.LabelEmpty.Name = "LabelEmpty";
            this.LabelEmpty.TabIndex = 1;
            this.LabelEmpty.Text = "Drop a folder of Cabrillo logs above. The contest, year and session are worked out from the logs.";
            this.LabelEmpty.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // TabPageAnalysis
            //
            this.TabPageAnalysis.Controls.Add(this.ListViewAnalysis);
            this.TabPageAnalysis.Name = "TabPageAnalysis";
            this.TabPageAnalysis.TabIndex = 1;
            this.TabPageAnalysis.Text = "Analysis";
            //
            // ListViewAnalysis
            //
            this.ListViewAnalysis.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.ListViewAnalysis.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.columnHeader2,
            this.columnHeader6,
            this.columnHeader13});
            this.ListViewAnalysis.Dock = System.Windows.Forms.DockStyle.Fill;
            this.ListViewAnalysis.FullRowSelect = true;
            this.ListViewAnalysis.HideSelection = false;
            this.ListViewAnalysis.Name = "ListViewAnalysis";
            this.ListViewAnalysis.TabIndex = 0;
            this.ListViewAnalysis.UseCompatibleStateImageBehavior = false;
            this.ListViewAnalysis.View = System.Windows.Forms.View.Details;
            this.ListViewAnalysis.MouseDoubleClick += new System.Windows.Forms.MouseEventHandler(this.ListViewAnalysis_MouseDoubleClick);
            //
            // columnHeader2
            //
            this.columnHeader2.Text = "Processed";
            this.columnHeader2.Width = 260;
            //
            // columnHeader6
            //
            this.columnHeader6.Text = "Total QSOs";
            this.columnHeader6.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            this.columnHeader6.Width = 90;
            //
            // columnHeader13
            //
            this.columnHeader13.Text = "Valid QSOs";
            this.columnHeader13.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            this.columnHeader13.Width = 90;
            //
            // TabPageScoring
            //
            this.TabPageScoring.Controls.Add(this.ListViewScore);
            this.TabPageScoring.Name = "TabPageScoring";
            this.TabPageScoring.TabIndex = 2;
            this.TabPageScoring.Text = "Scoring";
            //
            // ListViewScore
            //
            this.ListViewScore.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.ListViewScore.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.columnHeader3,
            this.columnHeader4,
            this.columnHeader5,
            this.columnHeader8,
            this.columnHeader11,
            this.columnHeader12,
            this.columnHeader9,
            this.columnHeader10});
            this.ListViewScore.Dock = System.Windows.Forms.DockStyle.Fill;
            this.ListViewScore.FullRowSelect = true;
            this.ListViewScore.HideSelection = false;
            this.ListViewScore.MultiSelect = false;
            this.ListViewScore.Name = "ListViewScore";
            this.ListViewScore.TabIndex = 0;
            this.ListViewScore.UseCompatibleStateImageBehavior = false;
            this.ListViewScore.View = System.Windows.Forms.View.Details;
            this.ListViewScore.DoubleClick += new System.EventHandler(this.ListViewScore_DoubleClick);
            this.ListViewScore.MouseDoubleClick += new System.Windows.Forms.MouseEventHandler(this.ListViewScore_MouseDoubleClick);
            //
            // columnHeader3
            //
            this.columnHeader3.Text = "Call";
            this.columnHeader3.Width = 260;
            //
            // columnHeader4
            //
            this.columnHeader4.Text = "Operator";
            this.columnHeader4.Width = 90;
            //
            // columnHeader5
            //
            this.columnHeader5.Text = "Station";
            this.columnHeader5.Width = 90;
            //
            // columnHeader8
            //
            this.columnHeader8.Text = "Total QSOs";
            this.columnHeader8.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            this.columnHeader8.Width = 85;
            //
            // columnHeader11
            //
            this.columnHeader11.Text = "Valid QSOs";
            this.columnHeader11.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            this.columnHeader11.Width = 85;
            //
            // columnHeader12
            //
            this.columnHeader12.Text = "Multipliers";
            this.columnHeader12.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            this.columnHeader12.Width = 85;
            //
            // columnHeader9
            //
            this.columnHeader9.Text = "Claimed score";
            this.columnHeader9.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            this.columnHeader9.Width = 100;
            //
            // columnHeader10
            //
            this.columnHeader10.Text = "Actual score";
            this.columnHeader10.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            this.columnHeader10.Width = 100;
            //
            // TabPageCompare
            //
            this.TabPageCompare.Controls.Add(this.ListViewCompare);
            this.TabPageCompare.Controls.Add(this.FlowCompareBar);
            this.TabPageCompare.Name = "TabPageCompare";
            this.TabPageCompare.TabIndex = 3;
            this.TabPageCompare.Text = "Compare logs";
            //
            // ListViewCompare
            //
            this.ListViewCompare.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.ListViewCompare.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.columnHeader15,
            this.columnHeader16,
            this.columnHeader17,
            this.columnHeader18,
            this.columnHeader19,
            this.columnHeader20,
            this.columnHeader21,
            this.columnHeader22,
            this.columnHeader23});
            this.ListViewCompare.Dock = System.Windows.Forms.DockStyle.Fill;
            this.ListViewCompare.FullRowSelect = true;
            this.ListViewCompare.HideSelection = false;
            this.ListViewCompare.Name = "ListViewCompare";
            this.ListViewCompare.TabIndex = 1;
            this.ListViewCompare.UseCompatibleStateImageBehavior = false;
            this.ListViewCompare.View = System.Windows.Forms.View.Details;
            //
            // columnHeader15
            //
            this.columnHeader15.Text = "Band";
            this.columnHeader15.Width = 70;
            //
            // columnHeader16
            //
            this.columnHeader16.Text = "Mode";
            this.columnHeader16.Width = 70;
            //
            // columnHeader17
            //
            this.columnHeader17.Text = "Date";
            this.columnHeader17.Width = 100;
            //
            // columnHeader18
            //
            this.columnHeader18.Text = "Time";
            this.columnHeader18.Width = 70;
            //
            // columnHeader19
            //
            this.columnHeader19.Text = "Exchange";
            this.columnHeader19.Width = 91;
            //
            // columnHeader20
            //
            this.columnHeader20.Text = "Sent";
            this.columnHeader20.Width = 80;
            //
            // columnHeader21
            //
            this.columnHeader21.Text = "Contact";
            this.columnHeader21.Width = 100;
            //
            // columnHeader22
            //
            this.columnHeader22.Text = "Exchange";
            this.columnHeader22.Width = 97;
            //
            // columnHeader23
            //
            this.columnHeader23.Text = "Received";
            this.columnHeader23.Width = 90;
            //
            // FlowCompareBar
            //
            this.FlowCompareBar.AutoSize = true;
            this.FlowCompareBar.Controls.Add(this.LabelLog1);
            this.FlowCompareBar.Controls.Add(this.TextBoxLog1);
            this.FlowCompareBar.Controls.Add(this.LabelLog2);
            this.FlowCompareBar.Controls.Add(this.TextBoxLog2);
            this.FlowCompareBar.Controls.Add(this.ButtonCompareLogs);
            this.FlowCompareBar.Controls.Add(this.ButtonOpenLogs);
            this.FlowCompareBar.Dock = System.Windows.Forms.DockStyle.Top;
            this.FlowCompareBar.Name = "FlowCompareBar";
            this.FlowCompareBar.Padding = new System.Windows.Forms.Padding(10, 10, 10, 10);
            this.FlowCompareBar.TabIndex = 0;
            //
            // LabelLog1
            //
            this.LabelLog1.AutoSize = true;
            this.LabelLog1.Margin = new System.Windows.Forms.Padding(3, 8, 3, 0);
            this.LabelLog1.Name = "LabelLog1";
            this.LabelLog1.TabIndex = 0;
            this.LabelLog1.Text = "Log 1 call sign";
            //
            // TextBoxLog1
            //
            this.TextBoxLog1.CharacterCasing = System.Windows.Forms.CharacterCasing.Upper;
            this.TextBoxLog1.Margin = new System.Windows.Forms.Padding(3, 4, 16, 3);
            this.TextBoxLog1.MaxLength = 15;
            this.TextBoxLog1.Name = "TextBoxLog1";
            this.TextBoxLog1.Size = new System.Drawing.Size(110, 23);
            this.TextBoxLog1.TabIndex = 1;
            this.TextBoxLog1.KeyDown += new System.Windows.Forms.KeyEventHandler(this.TextBoxCompare_KeyDown);
            //
            // LabelLog2
            //
            this.LabelLog2.AutoSize = true;
            this.LabelLog2.Margin = new System.Windows.Forms.Padding(3, 8, 3, 0);
            this.LabelLog2.Name = "LabelLog2";
            this.LabelLog2.TabIndex = 2;
            this.LabelLog2.Text = "Log 2 call sign";
            //
            // TextBoxLog2
            //
            this.TextBoxLog2.CharacterCasing = System.Windows.Forms.CharacterCasing.Upper;
            this.TextBoxLog2.Margin = new System.Windows.Forms.Padding(3, 4, 16, 3);
            this.TextBoxLog2.MaxLength = 15;
            this.TextBoxLog2.Name = "TextBoxLog2";
            this.TextBoxLog2.Size = new System.Drawing.Size(110, 23);
            this.TextBoxLog2.TabIndex = 3;
            this.TextBoxLog2.KeyDown += new System.Windows.Forms.KeyEventHandler(this.TextBoxCompare_KeyDown);
            //
            // ButtonCompareLogs
            //
            this.ButtonCompareLogs.AutoSize = true;
            this.ButtonCompareLogs.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.ButtonCompareLogs.BackColor = System.Drawing.Color.White;
            this.ButtonCompareLogs.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(209)))), ((int)(((byte)(209)))), ((int)(((byte)(209)))));
            this.ButtonCompareLogs.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.ButtonCompareLogs.MinimumSize = new System.Drawing.Size(0, 30);
            this.ButtonCompareLogs.Name = "ButtonCompareLogs";
            this.ButtonCompareLogs.Padding = new System.Windows.Forms.Padding(8, 0, 8, 0);
            this.ButtonCompareLogs.TabIndex = 4;
            this.ButtonCompareLogs.Text = "Compare";
            this.ButtonCompareLogs.UseVisualStyleBackColor = false;
            this.ButtonCompareLogs.Click += new System.EventHandler(this.ButtonCompareLogs_Click);
            //
            // ButtonOpenLogs
            //
            this.ButtonOpenLogs.AutoSize = true;
            this.ButtonOpenLogs.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.ButtonOpenLogs.BackColor = System.Drawing.Color.White;
            this.ButtonOpenLogs.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(209)))), ((int)(((byte)(209)))), ((int)(((byte)(209)))));
            this.ButtonOpenLogs.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.ButtonOpenLogs.Margin = new System.Windows.Forms.Padding(8, 3, 3, 3);
            this.ButtonOpenLogs.MinimumSize = new System.Drawing.Size(0, 30);
            this.ButtonOpenLogs.Name = "ButtonOpenLogs";
            this.ButtonOpenLogs.Padding = new System.Windows.Forms.Padding(8, 0, 8, 0);
            this.ButtonOpenLogs.TabIndex = 5;
            this.ButtonOpenLogs.Text = "Open logs";
            this.ButtonOpenLogs.UseVisualStyleBackColor = false;
            this.ButtonOpenLogs.Click += new System.EventHandler(this.ButtonOpenLogs_Click);
            //
            // TabPageSearchLogs
            //
            this.TabPageSearchLogs.Controls.Add(this.ListViewLogSearch);
            this.TabPageSearchLogs.Controls.Add(this.FlowSearchBar);
            this.TabPageSearchLogs.Name = "TabPageSearchLogs";
            this.TabPageSearchLogs.TabIndex = 4;
            this.TabPageSearchLogs.Text = "Log search";
            //
            // ListViewLogSearch
            //
            this.ListViewLogSearch.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.ListViewLogSearch.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.columnHeader14,
            this.columnHeader24,
            this.columnHeader25,
            this.columnHeader26,
            this.columnHeader27,
            this.columnHeader28});
            this.ListViewLogSearch.Dock = System.Windows.Forms.DockStyle.Fill;
            this.ListViewLogSearch.FullRowSelect = true;
            this.ListViewLogSearch.HideSelection = false;
            this.ListViewLogSearch.Name = "ListViewLogSearch";
            this.ListViewLogSearch.TabIndex = 1;
            this.ListViewLogSearch.UseCompatibleStateImageBehavior = false;
            this.ListViewLogSearch.View = System.Windows.Forms.View.Details;
            //
            // columnHeader14
            //
            this.columnHeader14.Text = "Operator";
            this.columnHeader14.Width = 100;
            //
            // columnHeader24
            //
            this.columnHeader24.Text = "Contact";
            this.columnHeader24.Width = 100;
            //
            // columnHeader25
            //
            this.columnHeader25.Text = "Band";
            this.columnHeader25.Width = 70;
            //
            // columnHeader26
            //
            this.columnHeader26.Text = "Mode";
            this.columnHeader26.Width = 70;
            //
            // columnHeader27
            //
            this.columnHeader27.Text = "Time";
            this.columnHeader27.Width = 150;
            //
            // columnHeader28
            //
            this.columnHeader28.Text = "Raw QSO";
            this.columnHeader28.Width = 500;
            //
            // FlowSearchBar
            //
            this.FlowSearchBar.AutoSize = true;
            this.FlowSearchBar.Controls.Add(this.LabelSearchCall);
            this.FlowSearchBar.Controls.Add(this.textBoxLogSearch);
            this.FlowSearchBar.Controls.Add(this.buttonLogSearch);
            this.FlowSearchBar.Dock = System.Windows.Forms.DockStyle.Top;
            this.FlowSearchBar.Name = "FlowSearchBar";
            this.FlowSearchBar.Padding = new System.Windows.Forms.Padding(10, 10, 10, 10);
            this.FlowSearchBar.TabIndex = 0;
            //
            // LabelSearchCall
            //
            this.LabelSearchCall.AutoSize = true;
            this.LabelSearchCall.Margin = new System.Windows.Forms.Padding(3, 8, 3, 0);
            this.LabelSearchCall.Name = "LabelSearchCall";
            this.LabelSearchCall.TabIndex = 0;
            this.LabelSearchCall.Text = "Find QSOs with call sign";
            //
            // textBoxLogSearch
            //
            this.textBoxLogSearch.CharacterCasing = System.Windows.Forms.CharacterCasing.Upper;
            this.textBoxLogSearch.Margin = new System.Windows.Forms.Padding(3, 4, 16, 3);
            this.textBoxLogSearch.MaxLength = 15;
            this.textBoxLogSearch.Name = "textBoxLogSearch";
            this.textBoxLogSearch.Size = new System.Drawing.Size(110, 23);
            this.textBoxLogSearch.TabIndex = 1;
            this.textBoxLogSearch.KeyDown += new System.Windows.Forms.KeyEventHandler(this.TextBoxLogSearch_KeyDown);
            //
            // buttonLogSearch
            //
            this.buttonLogSearch.AutoSize = true;
            this.buttonLogSearch.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.buttonLogSearch.BackColor = System.Drawing.Color.White;
            this.buttonLogSearch.Enabled = false;
            this.buttonLogSearch.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(209)))), ((int)(((byte)(209)))), ((int)(((byte)(209)))));
            this.buttonLogSearch.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.buttonLogSearch.MinimumSize = new System.Drawing.Size(0, 30);
            this.buttonLogSearch.Name = "buttonLogSearch";
            this.buttonLogSearch.Padding = new System.Windows.Forms.Padding(8, 0, 8, 0);
            this.buttonLogSearch.TabIndex = 2;
            this.buttonLogSearch.Text = "Search";
            this.buttonLogSearch.UseVisualStyleBackColor = false;
            this.buttonLogSearch.Click += new System.EventHandler(this.ButtonLogSearch_Click);
            //
            // MainForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(243)))), ((int)(((byte)(243)))), ((int)(((byte)(243)))));
            this.ClientSize = new System.Drawing.Size(1120, 780);
            this.Controls.Add(this.TableLayoutRoot);
            this.Controls.Add(this.StatusStripMain);
            this.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.MinimumSize = new System.Drawing.Size(1000, 640);
            this.Name = "MainForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "W6OP Contest Log Analyzer";
            this.Load += new System.EventHandler(this.MainForm_Load);
            this.Shown += new System.EventHandler(this.MainForm_Shown);
            this.StatusStripMain.ResumeLayout(false);
            this.StatusStripMain.PerformLayout();
            this.TableLayoutRoot.ResumeLayout(false);
            this.TableLayoutRoot.PerformLayout();
            this.TableLayoutTop.ResumeLayout(false);
            this.TableLayoutTop.PerformLayout();
            this.TableLayoutDetails.ResumeLayout(false);
            this.TableLayoutDetails.PerformLayout();
            this.TableLayoutWorkflow.ResumeLayout(false);
            this.TableLayoutWorkflow.PerformLayout();
            this.FlowSteps.ResumeLayout(false);
            this.FlowSteps.PerformLayout();
            this.FlowToolButtons.ResumeLayout(false);
            this.FlowToolButtons.PerformLayout();
            this.FlowTools.ResumeLayout(false);
            this.FlowTools.PerformLayout();
            this.TabControlMain.ResumeLayout(false);
            this.TabPageLogStatus.ResumeLayout(false);
            this.TabPageAnalysis.ResumeLayout(false);
            this.TabPageScoring.ResumeLayout(false);
            this.TabPageCompare.ResumeLayout(false);
            this.TabPageCompare.PerformLayout();
            this.FlowCompareBar.ResumeLayout(false);
            this.FlowCompareBar.PerformLayout();
            this.TabPageSearchLogs.ResumeLayout(false);
            this.TabPageSearchLogs.PerformLayout();
            this.FlowSearchBar.ResumeLayout(false);
            this.FlowSearchBar.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.FolderBrowserDialog LogFolderBrowserDialog;
        private System.ComponentModel.BackgroundWorker BackgroundWorkerLoadLogs;
        private System.ComponentModel.BackgroundWorker BackgroundWorkerScoreLogs;
        private System.ComponentModel.BackgroundWorker BackgroundWorkerAnalyzeLogs;
        private System.ComponentModel.BackgroundWorker BackgroundWorkerCallsAsLogged;
        private System.Windows.Forms.OpenFileDialog OpenCSVFileDialog;
        private System.Windows.Forms.OpenFileDialog OpenHawaiiCallFileDialog;
        private System.Windows.Forms.ToolTip ToolTipMain;
        private System.Windows.Forms.StatusStrip StatusStripMain;
        private System.Windows.Forms.ToolStripStatusLabel LabelProgress;
        private System.Windows.Forms.ToolStripProgressBar ProgressBarLoad;
        private System.Windows.Forms.TableLayoutPanel TableLayoutRoot;
        private System.Windows.Forms.TableLayoutPanel TableLayoutTop;
        private DropZone DropZoneFolder;
        private System.Windows.Forms.TableLayoutPanel TableLayoutDetails;
        private System.Windows.Forms.Label LabelDetailsTitle;
        private System.Windows.Forms.Label LabelDetailsSubtitle;
        private FactView FactContest;
        private FactView FactSession;
        private FactView FactYear;
        private FactView FactFolder;
        private FactView FactOutput;
        private System.Windows.Forms.Panel PanelDetailsSeparator;
        private FactView FactLogs;
        private FactView FactQsos;
        private FactView FactStatus;
        private System.Windows.Forms.Label LabelRule;
        private NoticeBanner BannerBlocked;
        private System.Windows.Forms.TableLayoutPanel TableLayoutWorkflow;
        private System.Windows.Forms.FlowLayoutPanel FlowSteps;
        private StepButton ButtonLoadLogs;
        private IconButton ButtonReloadLogs;
        private System.Windows.Forms.Label LabelArrow1;
        private StepButton ButtonStartAnalysis;
        private System.Windows.Forms.Label LabelArrow2;
        private StepButton ButtonScoreLogs;
        private System.Windows.Forms.FlowLayoutPanel FlowTools;
        private System.Windows.Forms.FlowLayoutPanel FlowToolButtons;
        private System.Windows.Forms.Label LabelTools;
        private System.Windows.Forms.Button ButtonQrzLogon;
        private System.Windows.Forms.Button ButtonCallsAsLogged;
        private System.Windows.Forms.Button ButtonCallLookup;
        private PageView TabControlMain;
        private ViewPage TabPageLogStatus;
        private CheckListView ListViewLoad;
        private System.Windows.Forms.ColumnHeader columnHeaderInclude;
        private System.Windows.Forms.ColumnHeader columnHeader1;
        private System.Windows.Forms.ColumnHeader columnHeader7;
        private System.Windows.Forms.Label LabelEmpty;
        private ViewPage TabPageAnalysis;
        private System.Windows.Forms.ListView ListViewAnalysis;
        private System.Windows.Forms.ColumnHeader columnHeader2;
        private System.Windows.Forms.ColumnHeader columnHeader6;
        private System.Windows.Forms.ColumnHeader columnHeader13;
        private ViewPage TabPageScoring;
        private System.Windows.Forms.ListView ListViewScore;
        private System.Windows.Forms.ColumnHeader columnHeader3;
        private System.Windows.Forms.ColumnHeader columnHeader4;
        private System.Windows.Forms.ColumnHeader columnHeader5;
        private System.Windows.Forms.ColumnHeader columnHeader8;
        private System.Windows.Forms.ColumnHeader columnHeader11;
        private System.Windows.Forms.ColumnHeader columnHeader12;
        private System.Windows.Forms.ColumnHeader columnHeader9;
        private System.Windows.Forms.ColumnHeader columnHeader10;
        private ViewPage TabPageCompare;
        private System.Windows.Forms.ListView ListViewCompare;
        private System.Windows.Forms.ColumnHeader columnHeader15;
        private System.Windows.Forms.ColumnHeader columnHeader16;
        private System.Windows.Forms.ColumnHeader columnHeader17;
        private System.Windows.Forms.ColumnHeader columnHeader18;
        private System.Windows.Forms.ColumnHeader columnHeader19;
        private System.Windows.Forms.ColumnHeader columnHeader20;
        private System.Windows.Forms.ColumnHeader columnHeader21;
        private System.Windows.Forms.ColumnHeader columnHeader22;
        private System.Windows.Forms.ColumnHeader columnHeader23;
        private System.Windows.Forms.FlowLayoutPanel FlowCompareBar;
        private System.Windows.Forms.Label LabelLog1;
        private System.Windows.Forms.TextBox TextBoxLog1;
        private System.Windows.Forms.Label LabelLog2;
        private System.Windows.Forms.TextBox TextBoxLog2;
        private System.Windows.Forms.Button ButtonCompareLogs;
        private System.Windows.Forms.Button ButtonOpenLogs;
        private ViewPage TabPageSearchLogs;
        private System.Windows.Forms.ListView ListViewLogSearch;
        private System.Windows.Forms.ColumnHeader columnHeader14;
        private System.Windows.Forms.ColumnHeader columnHeader24;
        private System.Windows.Forms.ColumnHeader columnHeader25;
        private System.Windows.Forms.ColumnHeader columnHeader26;
        private System.Windows.Forms.ColumnHeader columnHeader27;
        private System.Windows.Forms.ColumnHeader columnHeader28;
        private System.Windows.Forms.FlowLayoutPanel FlowSearchBar;
        private System.Windows.Forms.Label LabelSearchCall;
        private System.Windows.Forms.TextBox textBoxLogSearch;
        private System.Windows.Forms.Button buttonLogSearch;
    }
}
