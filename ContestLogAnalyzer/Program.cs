using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace W6OP.ContestLogAnalyzer
{
    static class Program
    {
        private static Icon appIcon;

        /// <summary>
        /// The app icon (AppIcon.ico, built by Icon\MakeIcon.ps1), with all its sizes, so
        /// each window shows a sharp one in its title bar and the taskbar.
        /// </summary>
        internal static Icon AppIcon
        {
            get
            {
                if (appIcon == null)
                {
                    using (var stream = typeof(Program).Assembly.GetManifestResourceStream("W6OP.ContestLogAnalyzer.AppIcon.ico"))
                    {
                        appIcon = new Icon(stream);
                    }
                }
                return appIcon;
            }
        }

        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        /// <param name="args">Optional: a folder of logs to load when the window opens.</param>
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // one copy at a time (2026-12-13): two copies share the output folders
            // and settings, so one could overwrite the other's reports or settings.
            // "Local\" makes it one copy per Windows session; a Debug build and the
            // installed app block each other too, as they share the same folders.
            using (Mutex singleCopy = new Mutex(true, @"Local\W6OP.ContestLogAnalyzer.SingleCopy", out bool firstCopy))
            {
                if (!firstCopy)
                {
                    BringRunningCopyForward();

                    if (args.Length > 0)
                    {
                        MessageBox.Show("The Contest Log Analyzer is already running. Drop the log folder on its window to load it.",
                            "Contest Log Analyzer", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    return;
                }

                Application.Run(new MainForm(args.Length > 0 ? args[0] : null));
            }
        }

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        private const int SW_RESTORE = 9;

        /// <summary>
        /// Brings the window of the copy that is already running to the front,
        /// restoring it if it is minimized.
        /// </summary>
        private static void BringRunningCopyForward()
        {
            using (Process current = Process.GetCurrentProcess())
            {
                foreach (Process other in Process.GetProcessesByName(current.ProcessName))
                {
                    using (other)
                    {
                        if (other.Id == current.Id || other.MainWindowHandle == IntPtr.Zero)
                        {
                            continue;
                        }

                        if (IsIconic(other.MainWindowHandle))
                        {
                            ShowWindow(other.MainWindowHandle, SW_RESTORE);
                        }
                        SetForegroundWindow(other.MainWindowHandle);
                        return;
                    }
                }
            }
        }
    }
}
