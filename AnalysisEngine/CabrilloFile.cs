using System;
using System.Collections.Generic;

namespace W6OP.ContestLogAnalyzer
{
    /// <summary>
    /// The lines of one Cabrillo log, sorted in a single pass: the first line
    /// of each header tag, the OPERATORS: lines, and the QSO and X-QSO lines.
    /// Replaces a separate search of the whole file for every header field.
    /// </summary>
    internal sealed class CabrilloFile
    {
        /// <summary>
        /// First line for each tag ("CALLSIGN:", "NAME:", ...). Tags are matched
        /// ignoring case, as CheckHeaderValues() always did.
        /// </summary>
        private readonly Dictionary<string, string> firstLineByTag = new Dictionary<string, string>(48, StringComparer.OrdinalIgnoreCase);

        public List<string> QSOLines { get; } = new List<string>();

        public List<string> XQSOLines { get; } = new List<string>();

        public List<string> OperatorLines { get; } = new List<string>();

        /// <summary>
        /// The first CONTEST: line, found the way ContestDetector.ReadContestHeader() finds it.
        /// </summary>
        public string ContestLine { get; private set; }

        public static CabrilloFile Read(string[] lines)
        {
            CabrilloFile file = new CabrilloFile();

            foreach (string line in lines)
            {
                file.Add(line);
            }

            return file;
        }

        /// <summary>
        /// The first line that starts with the tag, or null.
        /// </summary>
        public string Line(string tag)
        {
            return firstLineByTag.TryGetValue(tag, out string line) ? line : null;
        }

        private void Add(string line)
        {
            // QSO lines: the same rule as before, "QSO:" anywhere in the line;
            // "XQSO:" or "X-QSO:" anywhere makes it an X-QSO
            if (line.IndexOf("QSO:", StringComparison.Ordinal) >= 0)
            {
                if (line.IndexOf("XQSO:", StringComparison.Ordinal) >= 0 || line.IndexOf("X-QSO:", StringComparison.Ordinal) >= 0)
                {
                    XQSOLines.Add(line);
                }
                else
                {
                    QSOLines.Add(line);
                }

                // no header tag starts with QSO: or X-QSO:
                if (line.StartsWith("QSO:", StringComparison.Ordinal) || line.StartsWith("X-QSO:", StringComparison.Ordinal))
                {
                    return;
                }
            }

            int colon = line.IndexOf(':');
            if (colon <= 0)
            {
                return;
            }

            string tag = line.Substring(0, colon + 1);

            if (!firstLineByTag.ContainsKey(tag))
            {
                firstLineByTag.Add(tag, line);
            }

            if (string.Equals(tag, "OPERATORS:", StringComparison.OrdinalIgnoreCase))
            {
                OperatorLines.Add(line);
            }

            if (ContestLine == null && line.TrimStart().StartsWith("CONTEST:", StringComparison.OrdinalIgnoreCase))
            {
                ContestLine = line;
            }
        }
    }
}
