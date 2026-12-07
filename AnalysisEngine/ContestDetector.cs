using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace W6OP.ContestLogAnalyzer
{
    /// <summary>
    /// What a quick read of one log found: its CONTEST: header and its QSO times.
    /// </summary>
    public class LogScan
    {
        public FileInfo File { get; set; }

        /// <summary>
        /// The CONTEST: value as written, trimmed. Null when the line is missing or empty.
        /// </summary>
        public string ContestHeader { get; set; }

        /// <summary>
        /// The key this log votes under. Known contests share one key however
        /// they are spelled; an unknown value votes under its own upper case text.
        /// </summary>
        public string ContestKey { get; set; }

        /// <summary>
        /// The contest the header names, or Select when it names no contest this app scores.
        /// </summary>
        public ContestName Contest { get; set; } = ContestName.Select;

        public List<int> QsoTimes { get; } = new List<int>();
        public List<int> QsoYears { get; } = new List<int>();
    }

    /// <summary>
    /// The contest, session and year worked out from a folder of logs.
    /// </summary>
    public class DetectionResult
    {
        public List<LogScan> Logs { get; } = new List<LogScan>();

        /// <summary>
        /// The detected contest. Select means no contest has a majority.
        /// </summary>
        public ContestName Contest { get; set; } = ContestName.Select;

        /// <summary>
        /// The key that won the vote (only set when a contest was detected).
        /// </summary>
        public string ContestKey { get; set; }

        /// <summary>
        /// The key with more than half of the votes, even when it is a contest
        /// this app does not score. Null when no key has a majority.
        /// </summary>
        public string MajorityKey { get; set; }

        /// <summary>
        /// Votes per key, for messages.
        /// </summary>
        public Dictionary<string, int> ContestVotes { get; } = new Dictionary<string, int>();

        public int ContestVoteCount => ContestVotes.Values.Sum();

        /// <summary>
        /// Session_0 means no session (HQP) or, for CW Open, that no session has a majority.
        /// </summary>
        public Session Session { get; set; } = Session.Session_0;

        public Dictionary<Session, int> SessionVotes { get; } = new Dictionary<Session, int>();

        public int InSessionWindowQsoCount => SessionVotes.Values.Sum();

        public int Year { get; set; }

        public bool ContestDetermined => Contest != ContestName.Select;

        public bool SessionDetermined => Contest != ContestName.CW_OPEN || Session != Session.Session_0;

        public bool CanLoad => ContestDetermined && SessionDetermined;
    }

    /// <summary>
    /// Works out the contest, the CW Open session and the year from the logs
    /// themselves, so the user only has to pick a folder.
    ///
    /// Contest: each log with a non-empty CONTEST: line casts one vote. A contest
    /// is chosen only when it has more than half of the votes.
    ///
    /// CW Open session: every QSO in every log whose time falls in a session window
    /// (0000-0359, 1200-1559, 2000-2359 UTC) votes for that window. QSOs outside
    /// every window do not vote and dates are not used. A session is chosen only
    /// when it has more than half of the in-window QSOs.
    ///
    /// Year: the most common QSO year, used to name the output folder.
    /// </summary>
    public static class ContestDetector
    {
        private static readonly Dictionary<string, ContestName> KnownContests = new Dictionary<string, ContestName>
        {
            { "CWOPSOPEN", ContestName.CW_OPEN },
            { "CWOPEN", ContestName.CW_OPEN },
            { "CWOPSCWOPEN", ContestName.CW_OPEN },
            { "HIQSOPARTY", ContestName.HQP },
            { "HAWAIIQSOPARTY", ContestName.HQP },
            { "HQP", ContestName.HQP },
        };

        /// <summary>
        /// Read the logs and decide the contest, session and year.
        /// </summary>
        public static DetectionResult Detect(IEnumerable<FileInfo> files)
        {
            DetectionResult result = new DetectionResult();

            foreach (FileInfo file in files.OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase))
            {
                result.Logs.Add(ScanLog(file));
            }

            DecideContest(result);
            DecideSession(result);
            DecideYear(result);

            return result;
        }

        /// <summary>
        /// The contest a CONTEST: value names, or Select when it names no contest this app scores.
        /// </summary>
        public static ContestName ParseContest(string headerValue)
        {
            if (string.IsNullOrWhiteSpace(headerValue))
            {
                return ContestName.Select;
            }

            return KnownContests.TryGetValue(Normalize(headerValue), out ContestName contest) ? contest : ContestName.Select;
        }

        /// <summary>
        /// The value of the first CONTEST: line, trimmed, or null when it is missing or empty.
        /// </summary>
        public static string ReadContestHeader(IEnumerable<string> lines)
        {
            foreach (string line in lines)
            {
                string trimmed = line.TrimStart();
                if (trimmed.StartsWith("CONTEST:", StringComparison.OrdinalIgnoreCase))
                {
                    string value = trimmed.Substring(8).Trim();
                    return value.Length == 0 ? null : value;
                }
            }

            return null;
        }

        /// <summary>
        /// Upper case with everything but letters and digits removed, so
        /// "CW-OPEN", "cw open" and "CWOPEN" all become "CWOPEN".
        /// </summary>
        private static string Normalize(string value)
        {
            StringBuilder sb = new StringBuilder(value.Length);
            foreach (char c in value.ToUpperInvariant())
            {
                if (char.IsLetterOrDigit(c))
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private static LogScan ScanLog(FileInfo file)
        {
            LogScan scan = new LogScan { File = file };
            string[] lines;

            try
            {
                lines = System.IO.File.ReadAllLines(file.FullName);
            }
            catch (IOException)
            {
                return scan;
            }
            catch (UnauthorizedAccessException)
            {
                return scan;
            }

            scan.ContestHeader = ReadContestHeader(lines);

            if (scan.ContestHeader != null)
            {
                scan.Contest = ParseContest(scan.ContestHeader);
                scan.ContestKey = scan.Contest != ContestName.Select
                    ? scan.Contest.ToString()
                    : scan.ContestHeader.ToUpperInvariant();
            }

            foreach (string line in lines)
            {
                string trimmed = line.TrimStart();
                if (!trimmed.StartsWith("QSO:", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                // QSO: freq mode date time ...
                string[] fields = trimmed.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (fields.Length < 5)
                {
                    continue;
                }

                if (fields[4].Length == 4 && int.TryParse(fields[4], out int time))
                {
                    scan.QsoTimes.Add(time);
                }

                if (fields[3].Length >= 4 && int.TryParse(fields[3].Substring(0, 4), out int year) && year > 1900)
                {
                    scan.QsoYears.Add(year);
                }
            }

            return scan;
        }

        private static void DecideContest(DetectionResult result)
        {
            foreach (LogScan scan in result.Logs.Where(l => l.ContestKey != null))
            {
                result.ContestVotes.TryGetValue(scan.ContestKey, out int votes);
                result.ContestVotes[scan.ContestKey] = votes + 1;
            }

            if (result.ContestVotes.Count == 0)
            {
                return;
            }

            KeyValuePair<string, int> top = result.ContestVotes.OrderByDescending(v => v.Value).First();

            if (top.Value * 2 > result.ContestVoteCount)
            {
                // an unknown contest can win the vote, but it is not one this app scores
                ContestName contest = result.Logs.First(l => l.ContestKey == top.Key).Contest;
                result.MajorityKey = top.Key;

                if (contest != ContestName.Select)
                {
                    result.Contest = contest;
                    result.ContestKey = top.Key;
                }
            }
        }

        private static void DecideSession(DetectionResult result)
        {
            if (result.Contest != ContestName.CW_OPEN)
            {
                return;
            }

            result.SessionVotes[Session.Session_1] = 0;
            result.SessionVotes[Session.Session_2] = 0;
            result.SessionVotes[Session.Session_3] = 0;

            // all logs vote, including ones with header problems
            foreach (int time in result.Logs.SelectMany(l => l.QsoTimes))
            {
                Session session = SessionForTime(time);
                if (session != Session.Session_0)
                {
                    result.SessionVotes[session]++;
                }
            }

            KeyValuePair<Session, int> top = result.SessionVotes.OrderByDescending(v => v.Value).First();

            if (top.Value * 2 > result.InSessionWindowQsoCount)
            {
                result.Session = top.Key;
            }
        }

        private static void DecideYear(DetectionResult result)
        {
            IEnumerable<LogScan> logs = result.Logs;

            if (result.ContestDetermined)
            {
                logs = logs.Where(l => l.ContestKey == result.ContestKey);
            }

            List<int> years = logs.SelectMany(l => l.QsoYears).ToList();

            result.Year = years.Count == 0
                ? DateTime.UtcNow.Year
                : years.GroupBy(y => y).OrderByDescending(g => g.Count()).ThenByDescending(g => g.Key).First().Key;
        }

        /// <summary>
        /// The CW Open session a QSO time (HHMM, UTC) falls in, or Session_0 when it is outside every session.
        /// </summary>
        public static Session SessionForTime(int time)
        {
            if (time >= 0 && time <= 359)
            {
                return Session.Session_1;
            }

            if (time >= 1200 && time <= 1559)
            {
                return Session.Session_2;
            }

            if (time >= 2000 && time <= 2359)
            {
                return Session.Session_3;
            }

            return Session.Session_0;
        }

        /// <summary>
        /// "Session 2 (1200–1559)", UTC.
        /// </summary>
        public static string DescribeSession(Session session)
        {
            switch (session)
            {
                case Session.Session_1:
                    return "Session 1 (0000–0359)";
                case Session.Session_2:
                    return "Session 2 (1200–1559)";
                case Session.Session_3:
                    return "Session 3 (2000–2359)";
                default:
                    return "None";
            }
        }

        /// <summary>
        /// "Hawaii QSO Party", "CW Open".
        /// </summary>
        public static string DescribeContest(ContestName contest)
        {
            switch (contest)
            {
                case ContestName.CW_OPEN:
                    return "CW Open";
                case ContestName.HQP:
                    return "Hawaii QSO Party";
                default:
                    return "Not determined";
            }
        }
    }
}
