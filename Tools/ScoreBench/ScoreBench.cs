using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using W6OP.CallParser;
using W6OP.ContestLogAnalyzer;
using W6OP.PrintEngine;

// ScoreBench: a test harness, not part of the app. Loads a folder of logs like the app,
// analyzes and scores them, writes the reject and review reports and the CSV and PDF
// score sheets, and dumps every QSO property and a hash of each report, so two builds
// can be compared line by line. See README.md in this folder.
//
// Usage: ScoreBench <CW_OPEN|HQP> <logFolder> <workFolder> <dumpFile> <appExe>
//                   [badCallFile|-] [hawaiiCallFile] [qrz [call1,call2,...]]
// The contest year is 2026 and the CW Open session is 3 (fixed below).
// RUNINFO=1 in the environment also writes "Run info.txt" through MainForm.WriteRunInfo.
static class ScoreBench
{
    static int Main(string[] args)
    {
        ContestName contest = (ContestName)Enum.Parse(typeof(ContestName), args[0]);
        string logFolder = args[1], work = args[2], dump = args[3];
        Assembly app = Assembly.LoadFrom(args[4]);
        string inspect = Path.Combine(work, "Inspect"), working = Path.Combine(work, "Working"), report = Path.Combine(work, "Report"), review = Path.Combine(work, "Review"), score = Path.Combine(work, "Score");
        foreach (string d in new[] { inspect, working, report, review, score }) { if (Directory.Exists(d)) Directory.Delete(d, true); Directory.CreateDirectory(d); }

        PrefixFileParser parser = new PrefixFileParser();
        parser.ParsePrefixFile("");
        QrzSession qrz = new QrzSession();
        if (args.Length > 7 && args[7] == "qrz")
        {
            // the logon saved by the app, read through the app's own QrzCredentialStore; never printed
            Type store = app.GetType("W6OP.ContestLogAnalyzer.QrzCredentialStore");
            object[] p = new object[2];
            bool found = (bool)store.GetMethod("TryRead", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(null, p);
            if (!found) { Console.WriteLine("No saved QRZ.com logon"); return 1; }
            qrz.Logon((string)p[0], (string)p[1]);
            p[1] = null;
            Console.WriteLine("QRZ.com: logged on, subscriber " + qrz.IsSubscriber);
        }
        CallLookUp callLookUp = new CallLookUp(parser, qrz);
        if (args.Length > 8) foreach (string c in args[8].Split(',')) { QrzRecord r = callLookUp.LookUpQrz(c); Console.WriteLine("  " + c + ": " + (r == null ? "no QRZ.com record" : "DXCC " + r.Dxcc + ", state " + r.State + ", country " + r.Country + ", grid " + r.Grid + (r.IsSubscriptionLimited ? " (limited)" : ""))); }

        PrintManager pm = new PrintManager(contest, 2026) { InspectionFolder = inspect, WorkingFolder = working, ReportFolder = report, ReviewFolder = review, ScoreFolder = score };
        LogProcessor lp = new LogProcessor { ActiveContest = contest, LogSourceFolder = logFolder, InspectionFolder = inspect, WorkingFolder = working, _PrintManager = pm, CallLookUp = callLookUp };
        lp.Ohio = (Lookup<string, string>)Resource(app, "EmbedCounties_Ohio.txt").Replace("\r\n", "|").Split('|').Select(x => x.Split(',')).ToLookup(x => x[0], x => x[1]);
        lp.Kansas = (Lookup<string, string>)Resource(app, "EmbedCounties_Kansas.txt").Replace("\r\n", "|").Split('|').Select(x => x.Split(',')).ToLookup(x => x[0], x => x[1]);
        lp.CountryPrefixes = (Lookup<string, string>)Resource(app, "EmbedCountryPrefixes.txt").Replace("\r\n", "|").Split('|').Select(x => x.Split(',')).ToLookup(x => x[0], x => x[1]);
        if (args.Length > 6) lp.HawaiiCallList = Pairs(args[6]);

        var logs = new List<ContestLog>();
        Session session = contest == ContestName.CW_OPEN ? Session.Session_3 : Session.Session_0;
        int failed = 0;
        foreach (FileInfo f in new DirectoryInfo(logFolder).GetFiles("*.log").OrderBy(f => f.FullName.ToUpper()))
        {
            int before = logs.Count;
            if (lp.BuildContestLog(f, logs, session) != null || logs.Count == before) failed++;
        }

        LogAnalyzer la = new LogAnalyzer { ActiveContest = contest, CallLookUp = callLookUp };
        if (args.Length > 5 && args[5] != "-") la.BadCallList = Pairs(args[5]);
        string lastError = null;
        la.OnProgressUpdate += (v, a, b, p) => { if (v.StartsWith("Error")) lastError = v; };

        logs = logs.OrderBy(x => x.LogOwner).ToList();
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        Stopwatch sw = Stopwatch.StartNew();
        la.PreAnalyzeContestLogs(logs, lp.CallDictionary, lp.NameDictionary);
        sw.Stop();
        double analysisMs = sw.Elapsed.TotalMilliseconds;
        var t = new List<string>();
        sw.Restart();
        if (contest == ContestName.CW_OPEN) new ScoreCWOpen().ScoreContestLogs(logs); else new ScoreHQP().ScoreContestLogs(logs);
        t.Add("score " + sw.Elapsed.TotalMilliseconds.ToString("F0")); sw.Restart();
        pm.PrintLogSummaryReports(logs);
        t.Add("reject reports " + sw.Elapsed.TotalMilliseconds.ToString("F0")); sw.Restart();
        pm.PrintReviewReport(logs);
        t.Add("review report " + sw.Elapsed.TotalMilliseconds.ToString("F0")); sw.Restart();
        if (contest == ContestName.CW_OPEN) pm.PrintCWOpenCsvFile(logs); else pm.PrintHQPCSVFileEx(logs);
        t.Add("score csv " + sw.Elapsed.TotalMilliseconds.ToString("F0")); sw.Restart();
        var pdf = new PDFGenerator(contest, 2026) { ScoreFolder = score, FooterText = "W6OP Contest Log Analyzer TEST, scored 2026-12-13 12:00" };
        if (contest == ContestName.CW_OPEN) pdf.PrintCWOpenPdfScoreSheet(logs); else pdf.PrintHQPPdfScoreSheet(logs);
        t.Add("score pdf " + sw.Elapsed.TotalMilliseconds.ToString("F0")); sw.Stop(); sw.Restart(); pm.PrintLogSummaryReports(logs); t.Add("reject again " + sw.Elapsed.TotalMilliseconds.ToString("F0")); sw.Restart(); if (contest == ContestName.CW_OPEN) pdf.PrintCWOpenPdfScoreSheet(logs); else pdf.PrintHQPPdfScoreSheet(logs); t.Add("pdf again " + sw.Elapsed.TotalMilliseconds.ToString("F0")); sw.Stop();
        if (Environment.GetEnvironmentVariable("RUNINFO") == "1") RunInfoTest.Run(app, contest, logs, work, logFolder, args.Length > 6 ? args[6] : null, args.Length > 5 ? args[5] : null);
        Console.WriteLine("  ms: analysis " + analysisMs.ToString("F0") + ", " + string.Join(", ", t));
        sw.Stop();
        Console.WriteLine(contest + ": " + logs.Count + " logs (" + failed + " failed to load), " + logs.Sum(l => l.QSOCollection.Count) + " QSOs, analysis "
            + sw.Elapsed.TotalMilliseconds.ToString("F0") + " ms" + (lastError != null ? "  ERROR: " + lastError : ""));

        string[] skip = { "QsoID", "ParentLog", "NearestMatches", "MatchingQSO", "FirstMatchingQSO" };
        PropertyInfo[] props = typeof(QSO).GetProperties().Where(p => p.CanRead && !skip.Contains(p.Name)).OrderBy(p => p.Name).ToArray();
        var sb = new StringBuilder();
        foreach (ContestLog l in logs) sb.AppendLine("SCORE " + l.LogOwner + " " + string.Join(" ", typeof(ContestLog).GetProperties().Where(p => p.PropertyType.IsPrimitive || p.PropertyType == typeof(string)).OrderBy(p => p.Name).Select(p => p.Name + "=" + p.GetValue(l))) + " Entities=" + string.Join(",", l.Entities.OrderBy(e => e)));
        foreach (string f in new[] { report, review, score }.SelectMany(d => Directory.GetFiles(d)).OrderBy(f => f)) { byte[] bytes = File.ReadAllBytes(f); sb.AppendLine("FILE " + f.Substring(work.Length) + " " + bytes.Length + " " + (f.EndsWith(".pdf") ? "" : BitConverter.ToString(System.Security.Cryptography.SHA1.Create().ComputeHash(bytes)))); }
        sb.AppendLine(string.Join("|", props.Select(p => p.Name)) + "|MatchingQSO|FirstMatchingQSO|NearestMatches");
        foreach (ContestLog log in logs)
        {
            sb.AppendLine("== " + log.LogOwner);
            foreach (QSO q in log.QSOCollection)
                sb.AppendLine("  " + string.Join("|", props.Select(p => Convert.ToString(p.GetValue(q))))
                    + "|" + q.MatchingQSO?.RawQSO + "|" + q.FirstMatchingQSO?.RawQSO + "|" + string.Join(";", q.NearestMatches.Select(n => n.RawQSO)));
        }
        File.WriteAllText(dump, sb.ToString());
        return 0;
    }

    static string Resource(Assembly app, string name)
    {
        using (Stream s = app.GetManifestResourceStream(app.GetManifestResourceNames().Single(n => n.EndsWith(name))))
        using (StreamReader r = new StreamReader(s))
            return r.ReadToEnd();
    }

    static ILookup<string, string> Pairs(string file)
    {
        return File.ReadAllLines(file).Where(l => !string.IsNullOrWhiteSpace(l)).Select(l => l.Split(','))
            .Where(p => p.Length >= 2).ToLookup(p => p[0].Trim().ToUpperInvariant(), p => p[1].Trim().ToUpperInvariant());
    }
}

// Calls MainForm.WriteRunInfo with state set by reflection (test only)
static class RunInfoTest
{
    public static void Run(Assembly app, ContestName contest, List<ContestLog> logs, string baseFolder, string logFolder, string hiFile, string badFile)
    {
        Exception error = null;
        var th = new System.Threading.Thread(() =>
        {
            try
            {
                Type mf = app.GetType("W6OP.ContestLogAnalyzer.MainForm");
                object form = Activator.CreateInstance(mf);
                BindingFlags f = BindingFlags.Instance | BindingFlags.NonPublic;
                mf.GetField("ActiveContest", f).SetValue(form, contest);
                mf.GetField("ContestYear", f).SetValue(form, 2026);
                mf.GetField("BaseFolder", f).SetValue(form, baseFolder);
                mf.GetField("LogSourceFolder", f).SetValue(form, logFolder);
                mf.GetField("HawaiiCallListFile", f).SetValue(form, hiFile);
                mf.GetField("BadCallListFile", f).SetValue(form, badFile);
                var cl = (List<ContestLog>)mf.GetField("ContestLogs", f).GetValue(form); cl.Clear(); cl.AddRange(logs);
                Type le = mf.GetNestedType("LogEntry", BindingFlags.NonPublic); Type kind = mf.GetNestedType("LogEntryKind", BindingFlags.NonPublic);
                var entries = (System.Collections.IList)mf.GetField("LogEntries", f).GetValue(form);
                string[] files = Directory.GetFiles(logFolder, "*.log").OrderBy(x => x).ToArray();
                for (int i = 0; i < files.Length; i++)
                {
                    object e = Activator.CreateInstance(le);
                    le.GetField("File").SetValue(e, new FileInfo(files[i]));
                    // test states: the first file corrected, the second left out, the third unusable
                    le.GetField("Kind").SetValue(e, Enum.Parse(kind, i == 2 ? "AutoExcluded" : "Loaded"));
                    le.GetField("Included").SetValue(e, i != 1);
                    le.GetField("FromCorrected").SetValue(e, i == 0);
                    entries.Add(e);
                }
                mf.GetMethod("WriteRunInfo", f).Invoke(form, new object[] { new DateTime(2026, 12, 13, 12, 0, 0, DateTimeKind.Local) });
            }
            catch (Exception ex) { error = ex; }
        });
        th.SetApartmentState(System.Threading.ApartmentState.STA); th.Start(); th.Join();
        Console.WriteLine(error == null ? "run info written" : "run info ERROR: " + error);
    }
}
