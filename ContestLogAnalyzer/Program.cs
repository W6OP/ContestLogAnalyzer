using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace W6OP.ContestLogAnalyzer
{
    static class Program
    {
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
