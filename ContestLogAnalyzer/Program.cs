using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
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
            Application.Run(new MainForm(args.Length > 0 ? args[0] : null));
        }
    }
}
