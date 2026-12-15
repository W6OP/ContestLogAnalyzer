//using PdfFileWriter;
using CsvHelper;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
//using iTextSharp.text;
//using iTextSharp.text.pdf;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using W6OP.ContestLogAnalyzer;

namespace W6OP.PrintEngine
{
    public class PrintManager
    {
        public string WorkingFolder { get; set; }
        public string InspectionFolder { get; set; }
        public string ReportFolder { get; set; }
        public string LogFolder { get; set; }
        public string ScoreFolder { get; set; }
        public string ReviewFolder { get; set; }
        private string ContestDescription { get; set; }
        private ContestName ActiveContest { get; set; }
        private int ContestYear { get; set; }

        private List<Tuple<string, int, string, int>> CallNameCountList;

        /// <summary>
        /// Constructor
        /// </summary>
        public PrintManager(ContestName contestName, int contestYear)
        {
            ActiveContest = contestName;
            ContestYear = contestYear;

            switch (ActiveContest)
            {
                case ContestName.CW_OPEN:
                    ContestDescription = " CWO Box Scores Session ";
                    break;
                case ContestName.HQP:
                    ContestDescription = " Hawaii QSO Party ";
                    break;
            }
        }

        #region Print Scores as CSV

        /// <summary>
        /// Print the final score CSV file for the CWOpen.
        /// </summary>
        /// <param name="contestLogs"></param>
        public void PrintCWOpenCsvFile(List<ContestLog> contestLogs)
        {
            CWOpenScoreList scoreList;
            List<CWOpenScoreList> scores = new List<CWOpenScoreList>(500);
            ContestLog contestlog;
            List<QSO> validQsoList;
            string assisted = null;
            string reportFileName = null;
            string fileName = null;
            string session = null;
            string year = ContestYear.ToString();

            if (contestLogs[0].Session == 0)
            {
                session = "";
            }
            else
            {
                session = contestLogs[0].Session.ToString();
            }

            fileName = year + ContestDescription + session + ".csv";
            reportFileName = Path.Combine(ScoreFolder, fileName);

            contestLogs = contestLogs.OrderByDescending(o => (int)o.ActualScore).ToList();

            for (int i = 0; i < contestLogs.Count; i++)
            {
                contestlog = contestLogs[i];
                if (contestlog != null)
                {
                    assisted = "N";

                    // only look at valid QSOs
                    validQsoList = contestlog.QSOCollection.Where(q => q.CountsForScore).ToList();

                    if (contestlog.LogHeader.Assisted == CategoryAssisted.Assisted)
                    {
                        assisted = "Y";
                    }

                    if (contestlog.SO2R == true)
                    {
                        //so2r = "Y";
                    }

                    scoreList = new CWOpenScoreList
                    {
                        LogOwner = contestlog.LogOwner,
                        Operator = contestlog.Operator,
                        Station = contestlog.Station,
                        OperatorName = contestlog.OperatorName,
                        QSOCount = validQsoList.Count.ToString(),
                        Multipliers = contestlog.CWOpenTotalMultipliers.ToString(),
                        ActualScore = contestlog.ActualScore.ToString(),
                        Power = contestlog.LogHeader.Power.ToString(),
                        Assisted = assisted
                    };

                    scores.Add(scoreList);
                }
            }

            using (var writer = new StreamWriter(reportFileName))
            using (var csv = CsvWriter.Create(writer))
            {
                csv.WriteRecords(scores);
            }
        }

        /// <summary>
        /// Print the final score CSV file for the HQP.
        /// LogOwner,Operator,Station,Entity,QSOCount,Multipliers,Points,Score
        /// KH6TU,KH6TU,KH6TU,MAU,1586,139,0,522858
        /// AH6KO,AH6KO,AH6KO,HIL,733,65,0,202308
        /// 
        /// LogOwner,Operator,Station,Entity,QSOCount,Multipliers,Points,Score
        /// Call QTH PH CW  DG QSOs    HI mults    Score
        /// </summary>
        /// <param name="contestLogs"></param>
        public void PrintHQPCSVFileEx(List<ContestLog> contestLogs)
        {
            HQPScoreList scoreList;
            List<HQPScoreList> scores = new List<HQPScoreList>(500);
            ContestLog contestlog;
            List<QSO> validQsoList;
            string reportFileName = null;
            string fileName = null;
            string year = ContestYear.ToString();

            string qth;

            fileName = year + ContestDescription + ".csv";
            reportFileName = Path.Combine(ScoreFolder, fileName);

            contestLogs = contestLogs.OrderByDescending(o => (int)o.ActualScore).ToList();

            for (int i = 0; i < contestLogs.Count; i++)
            {
                contestlog = contestLogs[i];

                if (contestlog.IsHQPEntity)
                {
                    qth = contestlog.QSOCollection[0].OperatorEntity;
                }
                else
                {
                    if (contestlog.QSOCollection[0].OperatorEntity.Length > 2)
                    {
                        qth = "DX";
                    }
                    else
                    {
                        qth = contestlog.QSOCollection[0].OperatorEntity;
                    }

                }

                if (contestlog != null)
                {
                    string operatorCategory = Utility.GetDescription(contestlog.LogHeader.OperatorCategory);
                    string operatorPower = Utility.GetDescription(contestlog.LogHeader.Power);

                    // only look at valid QSOs
                    validQsoList = contestlog.QSOCollection.Where(q => q.CountsForScore).ToList();

                    //List<QSO> query = contestlog.QSOCollection.Where(q => q.CountsForScore).ToList();
                    //List<QSO> digiTotal = query.Where(q => q.Mode == QSOMode.DG).ToList();
                    //contestlog.DIGITotal = digiTotal.Count;

                    scoreList = new HQPScoreList
                    {
                        Call = contestlog.LogOwner,
                        QTH = qth, // contestlog.LogHeader.QTH, 
                        PH = contestlog.PhoneTotal.ToString(), // Phone total
                        CW = contestlog.CWTotal.ToString(), // CW total
                        DG = contestlog.DIGITotal.ToString(), // DIGI total
                        QSOs = validQsoList.Count.ToString(),
                        Mults = contestlog.HQPTotalMultipliers.ToString(),
                        Score = contestlog.ActualScore.ToString(),
                        Category = operatorCategory + " " + operatorPower,
                    };

                    scores.Add(scoreList);
                }
            }

            using (var writer = new StreamWriter(reportFileName))
            using (var csv = CsvWriter.Create(writer))
            {
                csv.WriteRecords(scores);
            }
        }

        #endregion

        #region Print Summary Report

        /// <summary>
        /// Print a report for each log listing the QSOs rejected and the reason for rejection.
        /// 
        /// CWO log checking results for 4K9W
        /// 
        /// Final: Valid QSOs:  2  Mults:  2  Score:  4 
        ///Category: LOW Checked:  2 
        /// </summary>
        /// <param name="contestLog"></param>
        public void PrintLogSummaryReports(List<ContestLog> contestLogs)
        {
            foreach (KeyValuePair<ContestLog, string> pair in ReportNames(contestLogs))
            {
                ContestLog contestLog = pair.Key;

                if (pair.Value == null)
                {
                    PrintLogSummaryReport(contestLog, contestLog.LogOwner);
                }
                else
                {
                    PrintLogSummaryReport(contestLog, HeaderCall(contestLog), pair.Value);
                }
            }
        }

        /// <summary>
        /// Each log's report is normally named after its owner. When an operator sends
        /// more than one log (WD6T and WD6T/KH6 both have the owner WD6T), each of those
        /// is named after the call in its header instead, with "/" as "-" (WD6T.rpt and
        /// WD6T-KH6.rpt), so one report doesn't overwrite the other. If that still isn't
        /// unique, the log's file name is added.
        /// Returns null for a log that keeps the usual name.
        /// </summary>
        /// <param name="contestLogs"></param>
        /// <returns>The report name for each log, in the order of the logs.</returns>
        public static List<KeyValuePair<ContestLog, string>> ReportNames(List<ContestLog> contestLogs)
        {
            HashSet<string> sharedOwners = new HashSet<string>(contestLogs
                .GroupBy(l => ReportFileCall(l.LogOwner))
                .Where(g => g.Count() > 1)
                .Select(g => g.Key));

            List<KeyValuePair<ContestLog, string>> names = new List<KeyValuePair<ContestLog, string>>(contestLogs.Count);
            Dictionary<string, int> headerNameCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            foreach (ContestLog contestLog in contestLogs)
            {
                if (sharedOwners.Contains(ReportFileCall(contestLog.LogOwner)))
                {
                    string name = HeaderReportName(contestLog);
                    headerNameCounts.TryGetValue(name, out int count);
                    headerNameCounts[name] = count + 1;
                }
            }

            foreach (ContestLog contestLog in contestLogs)
            {
                string name = null;

                if (sharedOwners.Contains(ReportFileCall(contestLog.LogOwner)))
                {
                    name = HeaderReportName(contestLog);

                    if (headerNameCounts[name] > 1)
                    {
                        name += "_" + Path.GetFileNameWithoutExtension(contestLog.LogHeader.LogFileName);
                    }
                }

                names.Add(new KeyValuePair<ContestLog, string>(contestLog, name));
            }

            return names;
        }

        private static string HeaderReportName(ContestLog contestLog)
        {
            return HeaderCall(contestLog).Replace("/", "-");
        }

        // the CALLSIGN: line as written, or the owner if it is missing
        private static string HeaderCall(ContestLog contestLog)
        {
            string call = contestLog.LogHeader.CallSignAsSent;

            if (string.IsNullOrEmpty(call) || call == "UNKNOWN")
            {
                call = contestLog.LogOwner;
            }

            return call;
        }

        // the usual report name: the call up to any "/"
        private static string ReportFileCall(string callsign)
        {
            if (callsign.IndexOf(@"/") != -1)
            {
                callsign = callsign.Substring(0, callsign.IndexOf(@"/"));
            }

            return callsign;
        }

        public void PrintLogSummaryReport(ContestLog contestLog, string callsign)
        {
            PrintLogSummaryReport(contestLog, ReportFileCall(callsign), null);
        }

        /// <summary>
        /// Write one log's reject report.
        /// </summary>
        /// <param name="contestLog"></param>
        /// <param name="callsign">The call shown in the report title.</param>
        /// <param name="reportName">The report file name without ".rpt"; null to use the call.</param>
        public void PrintLogSummaryReport(ContestLog contestLog, string callsign, string reportName)
        {
            string reportFileName = null;
            string message = null;
            var value = "";
            int session = contestLog.Session;

            reportFileName = Path.Combine(ReportFolder, (reportName ?? callsign) + ".rpt");

            // only look at invalid QSOs
            List<QSO> inValidQsoList = contestLog.QSOCollection.Where(q => q.Status == QSOStatus.InvalidQSO).ToList();

            try
            {
                using (StreamWriter sw = File.CreateText(reportFileName))
                {
                    // maybe add contest year later
                    switch (ActiveContest)
                    {
                        case ContestName.CW_OPEN:
                            sw.WriteLine("CWOpen log checking results for " + callsign + " in session " + session.ToString());
                            break;
                        case ContestName.HQP:
                            sw.WriteLine("Hawaii QSO Party log checking results for " + callsign);
                            break;
                    }

                    sw.WriteLine("");

                    if (!string.IsNullOrEmpty(contestLog.LogHeader.SoapBox))
                    {
                        sw.WriteLine(contestLog.LogHeader.SoapBox);
                        sw.WriteLine("");
                    }

                    if (contestLog.OutOfSessionQSOs.Count > 0)
                    {
                        sw.WriteLine("QSOs outside session " + session.ToString() + " get no credit:");
                        foreach (QSO qso in contestLog.OutOfSessionQSOs)
                        {
                            sw.WriteLine(qso.RawQSO);
                            sw.WriteLine(EnumHelper.GetDescription(RejectReason.InvalidSession));
                        }
                        sw.WriteLine("");
                    }

                    if (inValidQsoList.Count > 0)
                    {
                        foreach (QSO qso in inValidQsoList)
                        {
                            qso.HasBeenPrinted = false;
                        }

                        foreach (QSO qso in inValidQsoList)
                        {
                            //qso.HasBeenPrinted = false;
                            message = null;

                            if (qso.HasBeenPrinted)
                            {
                                continue;
                            }

                            if (qso.IsDuplicateMatch == false)
                            {
                                switch (ActiveContest)
                                {
                                    case ContestName.CW_OPEN:
                                        message = "QSO: " + "\t" + qso.Frequency + "\t" + qso.Mode + "\t" + qso.QsoDate + "\t" + qso.QsoTime + "\t" + qso.OperatorCall + "\t" + qso.SentSerialNumber.ToString() + "\t" +
                                                                       qso.OperatorName + "\t" + qso.ContactCall + "\t" + qso.ReceivedSerialNumber.ToString() + "\t" + qso.ContactName;
                                        break;
                                    case ContestName.HQP:
                                        message = "QSO: " + "\t" + qso.Frequency + "\t" + qso.Mode + "\t" + qso.QsoDate + "\t" + qso.QsoTime + "\t" + qso.OperatorCall + "\t" + qso.SentSerialNumber.ToString() + "\t" +
                                                                       qso.OperatorEntity + "\t" + qso.ContactCall + "\t" + qso.ReceivedSerialNumber.ToString() + "\t" + qso.ContactEntity;
                                        break;
                                }
                            }

                            switch (qso.ReasonRejected)
                            {
                                case RejectReason.ContactName:
                                    if (qso.MatchingQSO != null)
                                    {
                                        value = EnumHelper.GetDescription(qso.ReasonRejected) + " - " + qso.IncorrectValueMessage; // + " --> " + qso.MatchingQSO.ContactName;
                                    }
                                    else
                                    {
                                        value = EnumHelper.GetDescription(qso.ReasonRejected) + " - " + qso.IncorrectValueMessage;
                                    }
                                    break;
                                case RejectReason.OperatorName:
                                    if (qso.MatchingQSO != null)
                                    {
                                        value = EnumHelper.GetDescription(qso.ReasonRejected) + " - " + qso.IncorrectValueMessage;
                                    }
                                    else
                                    {
                                        value = EnumHelper.GetDescription(qso.ReasonRejected) + " - " + qso.IncorrectValueMessage;
                                    }
                                    break;
                                case RejectReason.Band:
                                    if (qso.MatchingQSO != null)
                                    {
                                        value = EnumHelper.GetDescription(qso.ReasonRejected) + " - " + qso.IncorrectValueMessage;
                                    }
                                    else
                                    {
                                        value = EnumHelper.GetDescription(qso.ReasonRejected) + " - " + qso.IncorrectValueMessage;
                                    }
                                    break;
                                case RejectReason.Mode:
                                    if (qso.MatchingQSO != null)
                                    {
                                        value = EnumHelper.GetDescription(qso.ReasonRejected) + " - " + qso.IncorrectValueMessage;
                                    }
                                    else
                                    {
                                        value = EnumHelper.GetDescription(qso.ReasonRejected) + " - " + qso.IncorrectValueMessage;
                                    }
                                    break;
                                case RejectReason.NoQSOMatch:
                                    value = EnumHelper.GetDescription(qso.ReasonRejected);
                                    break;
                                case RejectReason.NoQSO:
                                    value = EnumHelper.GetDescription(qso.ReasonRejected);
                                    break;
                                case RejectReason.BustedCallSign:
                                    if (qso.HasBeenPrinted == false)
                                    {
                                        message = "This QSO is not in the other operators log or the call may be busted: " + qso.IncorrectValueMessage;
                                        sw.WriteLine(message);

                                        PrintNearestMatches(qso, sw);
                                        sw.WriteLine("");
                                    }

                                    message = null;
                                    break;
                                case RejectReason.SerialNumber:
                                    if (qso.MatchingQSO != null)
                                    {
                                        value = EnumHelper.GetDescription(qso.ReasonRejected) + " - " + qso.IncorrectValueMessage; //+ " - " + qso.ReceivedSerialNumber + " --> " + qso.MatchingQSO.SentSerialNumber;
                                    }
                                    else
                                    {
                                        value = EnumHelper.GetDescription(qso.ReasonRejected);
                                    }
                                    break;
                                case RejectReason.EntityName:
                                    if (qso.MatchingQSO != null)
                                    {
                                        value = EnumHelper.GetDescription(qso.ReasonRejected) + " - " + qso.IncorrectDXEntityMessage; // + " --> " + qso.MatchingQSO.OperatorEntity;
                                    }
                                    else
                                    {
                                        value = EnumHelper.GetDescription(qso.ReasonRejected) + " - " + qso.IncorrectDXEntityMessage;
                                    }
                                    break;
                                case RejectReason.DuplicateQSO:
                                    if (qso.HasBeenPrinted == false)
                                    {
                                        message = "Duplicates ignored for scoring purposes:";
                                        sw.WriteLine(message);

                                        if (qso.HasBeenMatched)
                                        {
                                            PrintDuplicates(qso, sw);
                                        }
                                        sw.WriteLine("");
                                    }

                                    message = null;
                                    break;
                                case RejectReason.InvalidCall:
                                    value = EnumHelper.GetDescription(qso.ReasonRejected);
                                    break;
                                case RejectReason.InvalidTime:
                                    value = EnumHelper.GetDescription(qso.ReasonRejected);
                                    break;
                                case RejectReason.InvalidSession:
                                    value = EnumHelper.GetDescription(qso.ReasonRejected);
                                    break;
                                case RejectReason.InvalidEntity:
                                    if (qso.MatchingQSO != null)
                                    {
                                        value = EnumHelper.GetDescription(qso.ReasonRejected) + " - " + qso.IncorrectDXEntityMessage; // + " --> " + qso.MatchingQSO.OperatorEntity;
                                    }
                                    else
                                    {
                                        value = EnumHelper.GetDescription(qso.ReasonRejected) + " - " + qso.IncorrectDXEntityMessage;
                                    }
                                    break;
                                case RejectReason.NotCounted:
                                    value = EnumHelper.GetDescription(qso.ReasonRejected) + " - " + "Non Hawaiian Station";
                                    break;
                                case RejectReason.Marked_XQSO:
                                    value = EnumHelper.GetDescription(qso.ReasonRejected);
                                    break;
                                case RejectReason.MissingColumn:
                                    value = EnumHelper.GetDescription(qso.ReasonRejected);
                                    break;
                                case RejectReason.None:
                                    value = EnumHelper.GetDescription(qso.ReasonRejected);
                                    break;
                                default:
                                    if (qso.ReasonRejected != RejectReason.None)
                                    {
                                        value = EnumHelper.GetDescription(qso.ReasonRejected);
                                    }
                                    break;
                            }

                            if (message != null)
                            {
                                sw.WriteLine(value.ToString());
                                sw.WriteLine(message);

                                if (qso.MatchingQSO != null)
                                {
                                    switch (ActiveContest)
                                    {
                                        case ContestName.CW_OPEN:
                                            message = "QSO: " + "\t" + qso.MatchingQSO.Frequency + "\t" + qso.MatchingQSO.Mode + "\t" + qso.MatchingQSO.QsoDate + "\t" + qso.MatchingQSO.QsoTime + "\t" + qso.MatchingQSO.OperatorCall + "\t" + qso.MatchingQSO.SentSerialNumber.ToString() + "\t" +
                                          qso.MatchingQSO.OperatorName + "\t" + qso.MatchingQSO.ContactCall + "\t" + qso.MatchingQSO.ReceivedSerialNumber.ToString() + "\t" + qso.MatchingQSO.ContactName;
                                            break;
                                        case ContestName.HQP:
                                            message = "QSO: " + "\t" + qso.MatchingQSO.Frequency + "\t" + qso.MatchingQSO.Mode + "\t" + qso.MatchingQSO.QsoDate + "\t" + qso.MatchingQSO.QsoTime + "\t" + qso.MatchingQSO.OperatorCall + "\t" + qso.MatchingQSO.SentSerialNumber.ToString() + "\t" +
                                          qso.MatchingQSO.OperatorEntity + "\t" + qso.MatchingQSO.ContactCall + "\t" + qso.MatchingQSO.ReceivedSerialNumber.ToString() + "\t" + qso.MatchingQSO.ContactEntity;
                                            break;
                                    }

                                    sw.WriteLine(message);
                                }
                            }

                            sw.WriteLine("");
                        }
                    }
                    else
                    {
                        sw.WriteLine("Golden log with zero errors in session " + session.ToString() + ". Congratulations!");
                    }

                    AddFooter(contestLog, sw);
                }
            }
            catch (Exception)
            {
                throw;
            }
        }

        private void PrintNearestMatches(QSO qso, StreamWriter sw)
        {
            string message = "";

            switch (ActiveContest)
            {
                case ContestName.CW_OPEN:
                    message = "QSO: " + "\t" + qso.Frequency + "\t" + qso.Mode + "\t" + qso.QsoDate + "\t" + qso.QsoTime + "\t" + qso.OperatorCall + "\t" + qso.SentSerialNumber.ToString() + "\t" +
                  qso.OperatorName + "\t" + qso.ContactCall + "\t" + qso.ReceivedSerialNumber.ToString() + "\t" + qso.ContactName;
                    break;
                case ContestName.HQP:
                    message = "QSO: " + "\t" + qso.Frequency + "\t" + qso.Mode + "\t" + qso.QsoDate + "\t" + qso.QsoTime + "\t" + qso.OperatorCall + "\t" + qso.SentReport.ToString() + "\t" +
                  qso.OperatorEntity + "\t" + qso.ContactCall + "\t" + qso.ReceivedReport.ToString() + "\t" + qso.ContactEntity;
                    break;
            }

            sw.WriteLine(message);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="dupeListLocation"></param>
        /// <param name="sw"></param>
        private void PrintDuplicates(QSO qso, StreamWriter sw)
        {
            string message = "";

            QSO matchingQSO = qso.MatchingQSO;

            // a CW Open dupe's match is the other station's QSO, or none; the report
            // shows the QSO that counts ("First match") and the dupe instead
            if (ActiveContest != ContestName.CW_OPEN)
            {
                switch (ActiveContest)
                {
                    case ContestName.CW_OPEN:
                        message = "QSO: " + "\t" + matchingQSO.Frequency + "\t" + matchingQSO.Mode + "\t" + matchingQSO.QsoDate + "\t" + matchingQSO.QsoTime + "\t" + matchingQSO.OperatorCall + "\t" + matchingQSO.SentSerialNumber.ToString() + "\t" +
                       matchingQSO.OperatorName + "\t" + matchingQSO.ContactCall + "\t" + matchingQSO.ReceivedSerialNumber.ToString() + "\t" + matchingQSO.ContactName;
                        break;
                    case ContestName.HQP:
                        message = "QSO: " + "\t" + matchingQSO.Frequency + "\t" + matchingQSO.Mode + "\t" + matchingQSO.QsoDate + "\t" + matchingQSO.QsoTime + "\t" + matchingQSO.OperatorCall + "\t" + matchingQSO.SentSerialNumber.ToString() + "\t" +
                        matchingQSO.OperatorEntity + "\t" + matchingQSO.ContactCall + "\t" + matchingQSO.ReceivedSerialNumber.ToString() + "\t" + matchingQSO.ContactEntity;
                        break;
                }

                sw.WriteLine(message);
            }

            matchingQSO = qso.FirstMatchingQSO;
            sw.WriteLine("First match:");
            switch (ActiveContest)
            {
                case ContestName.CW_OPEN:
                    message = "QSO: " + "\t" + matchingQSO.Frequency + "\t" + matchingQSO.Mode + "\t" + matchingQSO.QsoDate + "\t" + matchingQSO.QsoTime + "\t" + matchingQSO.OperatorCall + "\t" + matchingQSO.SentSerialNumber.ToString() + "\t" +
                   matchingQSO.OperatorName + "\t" + matchingQSO.ContactCall + "\t" + matchingQSO.ReceivedSerialNumber.ToString() + "\t" + matchingQSO.ContactName;
                    break;
                case ContestName.HQP:
                    message = "QSO: " + "\t" + matchingQSO.Frequency + "\t" + matchingQSO.Mode + "\t" + matchingQSO.QsoDate + "\t" + matchingQSO.QsoTime + "\t" + matchingQSO.OperatorCall + "\t" + matchingQSO.SentSerialNumber.ToString() + "\t" +
                    matchingQSO.OperatorEntity + "\t" + matchingQSO.ContactCall + "\t" + matchingQSO.ReceivedSerialNumber.ToString() + "\t" + matchingQSO.ContactEntity;
                    break;
            }

            sw.WriteLine(message);

            matchingQSO = qso;
            sw.WriteLine("Duplicate match:");
            switch (ActiveContest)
            {
                case ContestName.CW_OPEN:
                    message = "QSO: " + "\t" + matchingQSO.Frequency + "\t" + matchingQSO.Mode + "\t" + matchingQSO.QsoDate + "\t" + matchingQSO.QsoTime + "\t" + matchingQSO.OperatorCall + "\t" + matchingQSO.SentSerialNumber.ToString() + "\t" +
                   matchingQSO.OperatorName + "\t" + matchingQSO.ContactCall + "\t" + matchingQSO.ReceivedSerialNumber.ToString() + "\t" + matchingQSO.ContactName;
                    break;
                case ContestName.HQP:
                    message = "QSO: " + "\t" + matchingQSO.Frequency + "\t" + matchingQSO.Mode + "\t" + matchingQSO.QsoDate + "\t" + matchingQSO.QsoTime + "\t" + matchingQSO.OperatorCall + "\t" + matchingQSO.SentSerialNumber.ToString() + "\t" +
                    matchingQSO.OperatorEntity + "\t" + matchingQSO.ContactCall + "\t" + matchingQSO.ReceivedSerialNumber.ToString() + "\t" + matchingQSO.ContactEntity;
                    break;
            }

            sw.WriteLine(message);

            matchingQSO.HasBeenPrinted = true;
        }

        /// <summary>
        /// Write out a report with the raw qsos that are Hawaii stations
        /// without a log and only worked FT8.
        /// </summary>
        /// <param name="rawQsos"></param>
        public void PrintHHawaiiQSOStoInspect(List<string> rawQsos)
        {
            string reportFileName = Path.Combine(InspectionFolder, "HawaiiGrid.rpt");

            try
            {
                using (StreamWriter sw = File.CreateText(reportFileName))
                {
                    foreach (string rawQso in rawQsos)
                    {
                        sw.WriteLine(rawQso);
                    }
                    sw.WriteLine("End of List");
                }
            }
            catch (Exception)
            {
                throw;
            }
        }

        /// <summary>
        /// Print a report for each log listing the QSOs rejected and the reason for rejection.
        /// 
        /// CWO log checking results for 4K9W
        /// 
        /// Final: Valid QSOs:  2  Mults:  2  Score:  4 
        ///Category: LOW Checked:  2 
        /// </summary>
        /// <param name="contestLog"></param>
        public void PrintReviewReport(List<ContestLog> contestLogs)
        {
            string reportFileName = null;
            string message = null;
            string callsign = null;
            //var value = "";
            int session = 1;

            reportFileName = Path.Combine(ReviewFolder, "Review.rpt");

            try
            {
                using (StreamWriter sw = File.CreateText(reportFileName))
                {
                    foreach (ContestLog contestLog in contestLogs)
                    {

                        session = contestLog.Session;
                        callsign = contestLog.LogOwner;

                        // strip "/" from callsign
                        if (callsign.IndexOf(@"/") != -1)
                        {
                            callsign = callsign.Substring(0, callsign.IndexOf(@"/"));
                        }

                        // only look at invalid QSOs
                        List<QSO> reviewQsoList = contestLog.QSOCollection.Where(q => q.Status == QSOStatus.ReviewQSO).ToList();

                        if (reviewQsoList.Count > 0)
                        {

                            // maybe add contest year later
                            switch (ActiveContest)
                            {
                                case ContestName.CW_OPEN:
                                    sw.WriteLine("Log checking results for " + callsign + " in session " + session.ToString());
                                    break;
                                case ContestName.HQP:
                                    sw.WriteLine("Log checking results for " + callsign);
                                    break;
                            }

                            sw.WriteLine("");

                            if (!string.IsNullOrEmpty(contestLog.LogHeader.SoapBox))
                            {
                                sw.WriteLine(contestLog.LogHeader.SoapBox);
                                sw.WriteLine("");
                            }

                            foreach (QSO qso in reviewQsoList)
                            {
                                switch (ActiveContest)
                                {
                                    case ContestName.CW_OPEN:
                                        message = "QSO: " + "\t" + qso.Frequency + "\t" + qso.Mode + "\t" + qso.QsoDate + "\t" + qso.QsoTime + "\t" + qso.OperatorCall + "\t" + qso.SentSerialNumber.ToString() + "\t" +
                                           qso.OperatorName + "\t" + qso.ContactCall + "\t" + qso.ReceivedSerialNumber.ToString() + "\t" + qso.ContactName;
                                        break;
                                    case ContestName.HQP:
                                        message = "QSO: " + "\t" + qso.Frequency + "\t" + qso.Mode + "\t" + qso.QsoDate + "\t" + qso.QsoTime + "\t" + qso.OperatorCall + "\t" + qso.SentSerialNumber.ToString() + "\t" +
                                           qso.OperatorEntity + "\t" + qso.ContactCall + "\t" + qso.ReceivedSerialNumber.ToString() + "\t" + qso.ContactEntity;
                                        break;
                                }

                                // should only be one reason so lets change the collection type
                                //foreach (var key in qso.GetRejectReasons().Keys)
                                //{
                                //   value = EnumHelper.GetDescription(qso.ReasonRejected);
                                //}

                                sw.WriteLine(message + "\t" + EnumHelper.GetDescription(qso.ReasonRejected));
                                sw.WriteLine("");
                            }
                            sw.WriteLine("---------------------------------------");
                            sw.WriteLine("");
                        }
                    }
                }
            }
            catch (Exception)
            {
                throw;
            }
        }

        /// <summary>
        /// Add the footer (summary) to the report
        /// </summary>
        /// <param name="contestLog"></param>
        /// <param name="sw"></param>
        /// <returns></returns>
        private void AddFooter(ContestLog contestLog, StreamWriter sw)
        {
            string message = "";
            int totalQSOs = 0;
            int totalValidQSOs = 0;
            int totalInvalidQSOs = 0;
            int totalPhoneQSOS = 0;
            int totalCWQSOs = 0;
            int totalDigiQSOS = 0;
            int totalValidPhoneQSOS = 0;
            int totalValidCWQSOs = 0;
            int totalValidDigiQSOS = 0;
            int totalDupeQSOs = 0;
            int multiplierCount = 0;
            int score = 0;
            int totalPoints;

            totalQSOs = contestLog.QSOCollection.Count;

            // count everything in one pass over the log
            foreach (QSO qso in contestLog.QSOCollection)
            {
                bool isValid = qso.CountsForScore;

                if (isValid)
                {
                    totalValidQSOs++;
                }
                else if (qso.Status == QSOStatus.InvalidQSO)
                {
                    totalInvalidQSOs++;
                }

                if (qso.IsDuplicateMatch)
                {
                    totalDupeQSOs++;
                }

                switch (EnumHelper.GetDescription(qso.Mode))
                {
                    case "PH":
                        totalPhoneQSOS++;
                        if (isValid) { totalValidPhoneQSOS++; }
                        break;
                    case "CW":
                        totalCWQSOs++;
                        if (isValid) { totalValidCWQSOs++; }
                        break;
                    case "DG":
                        totalDigiQSOS++;
                        if (isValid) { totalValidDigiQSOS++; }
                        break;
                }
            }

            switch (ActiveContest)
            {
                case ContestName.CW_OPEN:
                    multiplierCount = contestLog.CWOpenTotalMultipliers;
                    break;
                case ContestName.HQP:
                    multiplierCount = contestLog.HQPTotalMultipliers;
                    break;
            };

            totalPoints = contestLog.TotalPoints;

            // this should really be in Scoring but it doesn't work there
            score = multiplierCount * totalPoints; //contestLog.ActualScore;

            sw.WriteLine(message);

            if (contestLog.IsCheckLog)
            {
                sw.WriteLine("CHECKLOG::: --------------------------");
                sw.WriteLine(message);
            }
            switch (ActiveContest)
            {
                case ContestName.CW_OPEN:
                    message = string.Format(" Final:   Valid QSOs: {0}   Mults: {1}   Score: {2}", totalValidQSOs.ToString(), multiplierCount.ToString(), score.ToString());
                    sw.WriteLine(message);
                    break;
                case ContestName.HQP:
                    if (contestLog.IsHQPEntity)
                    {
                        message = string.Format(" Total QSOs: {0}   Valid QSOs: {1}  Invalid QSOs: {2}  Dupes: {3}",
                            totalQSOs.ToString(), totalValidQSOs.ToString(), totalInvalidQSOs.ToString(), totalDupeQSOs.ToString());
                        sw.WriteLine(message);

                        message = string.Format(" Valid PH: {0}({1})  Valid CW: {2}({3})   Valid DG: {4}({5})", totalValidPhoneQSOS.ToString(), totalPhoneQSOS.ToString(), totalValidCWQSOs.ToString(), totalCWQSOs.ToString(), totalValidDigiQSOS.ToString(), totalDigiQSOS.ToString());
                        sw.WriteLine(message);

                        message = string.Format(" HQP Mults: {0}   NonHQP Mults: {1}   Total Mults: {2}", contestLog.HQPMultipliers.ToString(), contestLog.NonHQPMultipliers.ToString(), multiplierCount.ToString());
                        sw.WriteLine(message);

                        message = string.Format(" Points: {0}  Score: {1}", totalPoints.ToString(), score.ToString());
                        sw.WriteLine(message);
                    }
                    else
                    {
                        message = string.Format(" Final:   Valid QSOs: {0}  Invalid QSOs: {1} Dupes: {2}",
                            totalValidQSOs.ToString(), totalInvalidQSOs.ToString(), totalDupeQSOs.ToString());
                        sw.WriteLine(message);

                        message = string.Format(" Valid PH: {0}({1})  Valid CW: {2}({3})   Valid DG: {4}({5})", totalValidPhoneQSOS.ToString(), totalPhoneQSOS.ToString(), totalValidCWQSOs.ToString(), totalCWQSOs.ToString(), totalValidDigiQSOS.ToString(), totalDigiQSOS.ToString());
                        sw.WriteLine(message);

                        message = string.Format(" HQP Mults: {0} Total Mults: {1}", contestLog.HQPMultipliers.ToString(), multiplierCount.ToString());
                        sw.WriteLine(message);

                        message = string.Format(" Points: {0}  Score: {1}", totalPoints.ToString(), score.ToString());
                        sw.WriteLine(message);
                    }
                    break;
            }

            message = string.Format(" Category:   {0}   Power: {1} ", contestLog.LogHeader.OperatorCategory, contestLog.LogHeader.Power);
            sw.WriteLine(message);

            PrintMultipliers(contestLog, sw);
        }

        /// <summary>
        /// Print the list of multipliers for the HQP.
        /// </summary>
        /// <param name="contestLog">ContestLog</param>
        /// <param name="sw">StreamWriter</param>
        private void PrintMultipliers(ContestLog contestLog, StreamWriter sw)
        {
            if (ActiveContest == ContestName.HQP)
            {
                sw.WriteLine("");
                sw.WriteLine(" Multipliers:");

                if (contestLog.Entities != null)
                {
                    var list = contestLog.EntitiesList;
                    foreach (var keyValuePair in list)
                    {
                        sw.WriteLine(keyValuePair.Value);
                    }
                }
            }
        }

        #endregion

        #region PrintInspectionReport

        public void PrintInspectionReport(string fileName, string failReason)
        {
            //create a text file with the reason for the rejection
            using (StreamWriter sw = File.CreateText(Path.Combine(InspectionFolder, fileName)))
            {
                sw.WriteLine(failReason);
            }
        }

        #endregion

        #region Calls as logged

        /// <summary>
        /// Write the Calls as logged workbook (called the Pre-analysis report until
        /// 3.0.15): for every call in the logs, what the other stations logged for
        /// it (the location in the HQP, the name in the CW Open) and how many times.
        /// It can be written before or after analysis and changes nothing.
        /// </summary>
        /// <param name="reportPath"></param>
        /// <param name="session"></param>
        /// <param name="contestLogs"></param>
        public void PrintCallsAsLogged(string reportPath, string session, List<ContestLog> contestLogs)
        {
            ListUniqueCallNamePairs(reportPath, session, contestLogs);
        }

        /// <summary>
        /// Create the workbook and its first sheet, one row for each distinct pair of
        /// call and value (location or name).
        /// </summary>
        /// <param name="reportPath"></param>
        /// <param name="session"></param>
        /// <param name="contestLogs"></param>
        private void ListUniqueCallNamePairs(string reportPath, string session, List<ContestLog> contestLogs)
        {
            string header1 = "Call Sign";
            string header2 = null;
            string workbookName = null;
            string fileName = null;

            List<Tuple<string, string>> distinctCallNamePairs;

            switch (ActiveContest)
            {
                case ContestName.HQP:
                    header2 = "Location";
                    workbookName = "Every call and location";
                    fileName = Path.Combine(reportPath, "Calls as logged.xlsx");
                    break;
                case ContestName.CW_OPEN:
                    header2 = "Operator Name";
                    workbookName = "Every call and name";
                    fileName = Path.Combine(reportPath, "Calls as logged " + session + ".xlsx");
                    break;
            }

            FileInfo newFile = new FileInfo(fileName);

            if (newFile.Exists)
            {
                newFile.Delete();  // ensures we create a new workbook
            }

            distinctCallNamePairs = CollectAllCallNamePairs(contestLogs);

            using (SpreadsheetDocument document = SpreadsheetDocument.Create(fileName, SpreadsheetDocumentType.Workbook))
            {
                // add workbookpart
                WorkbookPart workbookPart = CreateWorkBookPart(document);

                WorksheetPart worksheetPart = AddWorkSheetPart(workbookPart);

                AddWorkSheet(workbookPart, worksheetPart, workbookName);

                // Get the sheetData cell table.
                SheetData sheetData = worksheetPart.Worksheet.GetFirstChild<SheetData>();

                // row 1 is the headings, the pairs start on row 2
                AppendRow(sheetData, 1, (header1, false), (header2, false));

                for (int i = 0; i < distinctCallNamePairs.Count; i++)
                {
                    AppendRow(sheetData, (uint)i + 2, (distinctCallNamePairs[i].Item1, false), (distinctCallNamePairs[i].Item2, false));
                }

                ListCallNameOccurences(contestLogs, document, distinctCallNamePairs);
            }
        }

        /// <summary>
        /// Add to the workbook and worksheet.
        /// This lists every call sign, the total number of times that cal was referenced
        /// and a count of each different entity that call sign has listed.
        /// </summary>
        /// <param name="callNameCountList"></param>
        /// <param name="_BaseReportFolder"></param>
        /// <param name="v"></param>
        private void ListCallNameOccurences(List<ContestLog> contestLogs, SpreadsheetDocument document, List<Tuple<string, string>> distinctCallNamePairs)
        {
            string worksheetName = null;
            string header1 = "Call Sign";
            string header2 = null;
            string header3 = null;
            string header4 = null;

            switch (ActiveContest)
            {
                case ContestName.HQP:
                    worksheetName = @"Counts";
                    header2 = "Total";
                    header3 = "Location";
                    header4 = "Count";
                    break;
                case ContestName.CW_OPEN:
                    worksheetName = @"Counts";
                    header2 = "Total";
                    header3 = "Operator Name";
                    header4 = "Count";
                    break;
            }

            CallNameCountList = CollectCallNameHitData(distinctCallNamePairs, contestLogs);

            using (document)
            {
                WorkbookPart workbookPart = document.WorkbookPart;

                // Add another worksheet with data
                WorksheetPart worksheetPart = AddWorkSheetPart(workbookPart);
                AddWorkSheet(workbookPart, worksheetPart, worksheetName);

                SheetData sheetData = worksheetPart.Worksheet.GetFirstChild<SheetData>();

                // row 1 is the headings, the counts start on row 2
                AppendRow(sheetData, 1, (header1, false), (header2, false), (header3, false), (header4, false));

                for (int i = 0; i < CallNameCountList.Count; i++)
                {
                    Tuple<string, int, string, int> callNameCount = CallNameCountList[i];

                    // the total is only shown on the first row of each call
                    AppendRow(sheetData, (uint)i + 2,
                        (callNameCount.Item1, false),
                        (callNameCount.Item2 != 0 ? callNameCount.Item2.ToString() : null, true),
                        (callNameCount.Item3, false),
                        (callNameCount.Item4.ToString(), true));
                }
            }
        }

        /// <summary>
        /// Add a row with one cell per value, in columns A, B, C, ... A null
        /// value leaves the cell empty.
        /// </summary>
        /// <param name="sheetData"></param>
        /// <param name="rowIndex">1 based</param>
        /// <param name="cells">the value and whether it is a number</param>
        private static void AppendRow(SheetData sheetData, uint rowIndex, params (string Value, bool IsNumber)[] cells)
        {
            Row row = new Row() { RowIndex = rowIndex };
            sheetData.Append(row);

            for (int column = 0; column < cells.Length; column++)
            {
                Cell cell = new Cell() { CellReference = (char)('A' + column) + rowIndex.ToString() };

                if (cells[column].Value != null)
                {
                    cell.CellValue = new CellValue(cells[column].Value);
                }

                cell.DataType = new EnumValue<CellValues>(cells[column].IsNumber ? CellValues.Number : CellValues.String);
                row.Append(cell);
            }
        }

        #endregion

        #region Excel Functions

        /// <summary>
        /// 
        /// </summary>
        /// <param name="document"></param>
        /// <returns></returns>
        private WorkbookPart CreateWorkBookPart(SpreadsheetDocument document)
        {
            WorkbookPart workbookPart = document.AddWorkbookPart();
            workbookPart.Workbook = new Workbook();

            return workbookPart;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="workbookPart"></param>
        /// <returns></returns>
        private WorksheetPart AddWorkSheetPart(WorkbookPart workbookPart)
        {
            WorksheetPart worksheetPart = workbookPart.AddNewPart<WorksheetPart>();
            worksheetPart.Worksheet = new Worksheet(new SheetData());

            return worksheetPart;
        }

        /// <summary>
        /// http://stackoverflow.com/questions/9120544/openxml-multiple-sheets
        /// </summary>
        /// <param name="workbookPart"></param>
        /// <param name="worksheetPart"></param>
        /// <param name="name"></param>
        private void AddWorkSheet(WorkbookPart workbookPart, WorksheetPart worksheetPart, string sheetName)
        {
            uint sheetId = 1;
            Sheet sheet = null;

            Sheets sheets = workbookPart.Workbook.GetFirstChild<Sheets>();

            if (sheets != null && sheets.Elements<Sheet>().Count() > 0)
            {
                sheetId = sheets.Elements<Sheet>().Select(s => s.SheetId.Value).Max() + 1;
                string relationshipId = workbookPart.GetIdOfPart(worksheetPart);
                sheet = new Sheet() { Id = relationshipId, SheetId = sheetId, Name = sheetName };
            }
            else
            {
                sheets = workbookPart.Workbook.AppendChild(new Sheets());
                sheet = new Sheet() { Id = workbookPart.GetIdOfPart(worksheetPart), SheetId = sheetId, Name = sheetName };
            }

            sheets.Append(sheet);
        }

        #endregion

        /// <summary>
        /// What the operator copied from the other station: the name in the CW Open,
        /// the district, state, province or DX in the HQP. The HQP keeps it in
        /// ContactEntity and leaves ContactName empty.
        /// </summary>
        /// <param name="qso"></param>
        /// <returns></returns>
        private string ReceivedNameOrEntity(QSO qso)
        {
            return ActiveContest == ContestName.HQP ? qso.ContactEntity : qso.ContactName;
        }

        /// <summary>
        /// Get a list of all distinct call/name (or call/entity) pairs grouped by call sign.
        /// This is used for the bad call list.
        /// </summary>
        /// <param name="contestLogList"></param>
        private List<Tuple<string, string>> CollectAllCallNamePairs(List<ContestLog> contestLogList)
        {
            // list of all distinct call/name pairs
            List<Tuple<string, string>> distinctCallNamePairs = contestLogList.SelectMany(z => z.QSOCollection)
              .Select(r => new Tuple<string, string>(r.ContactCall, ReceivedNameOrEntity(r)))
              .GroupBy(p => new Tuple<string, string>(p.Item1, p.Item2))
              .Select(g => g.First())
              .OrderBy(q => q.Item1)
              .ToList();

            return distinctCallNamePairs;
        }

        /// <summary>
        /// Take the list of distinct call signs and a list of all call/name pairs. For every
        /// call sign see how many times it was used. Also, get the call and name combination
        /// and see how many times each name was used.
        /// </summary>
        /// <param name="distinctCallNamePairs"></param>
        /// <param name="contestLogList"></param>
        /// <returns></returns>
        private List<Tuple<string, int, string, int>> CollectCallNameHitData(List<Tuple<string, string>> distinctCallNamePairs, List<ContestLog> contestLogList)
        {
            string currentCall = "";
            string previousCall = "";
            int count = 0;

            CallNameCountList = new List<Tuple<string, int, string, int>>();

            // count every call and every call/name pair in one pass over the QSOs
            // (this used to search all the QSOs twice for every pair)
            Dictionary<string, int> callCounts = new Dictionary<string, int>();
            Dictionary<(string Call, string Name), int> callNameCounts = new Dictionary<(string Call, string Name), int>();

            foreach (QSO qso in contestLogList.SelectMany(z => z.QSOCollection))
            {
                callCounts.TryGetValue(qso.ContactCall, out int calls);
                callCounts[qso.ContactCall] = calls + 1;

                string received = ReceivedNameOrEntity(qso);

                callNameCounts.TryGetValue((qso.ContactCall, received), out int names);
                callNameCounts[(qso.ContactCall, received)] = names + 1;
            }

            for (int i = 0; i < distinctCallNamePairs.Count; i++)
            {
                string call = distinctCallNamePairs[i].Item1;
                string name = distinctCallNamePairs[i].Item2;

                if (previousCall != call)
                {
                    previousCall = call;
                    currentCall = call;
                    count = callCounts[call];
                }
                else
                {
                    currentCall = "";
                    count = 0;
                }

                Tuple<string, int, string, int> tuple = new Tuple<string, int, string, int>(currentCall, count, name, callNameCounts[(call, name)]);

                CallNameCountList.Add(tuple);
            }

            return CallNameCountList;
        }

    } // end class
}
