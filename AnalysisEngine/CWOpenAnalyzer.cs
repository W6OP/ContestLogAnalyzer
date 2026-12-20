using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace W6OP.ContestLogAnalyzer
{
    internal class CWOpenAnalyzer
    {
        internal LogAnalyzer logAnalyzer;

        private const int TimeInterval = 10;

        internal CWOpenAnalyzer(LogAnalyzer logAnalyzerMain)
        {
            logAnalyzer = logAnalyzerMain;
        }

        /// <summary>
        /// CW Open rules: a station may be worked once per band in each session.
        /// A dupe on the same band counts zero points, with no penalty, and stays
        /// in the log. Runs after every log has been matched, so only QSOs that
        /// still count are compared: the first of them with a call on a band, by
        /// date and time, counts and later ones are dupes. A QSO that was rejected
        /// (for example one the other station never logged, worked again a minute
        /// later) doesn't make the next one a dupe. X-QSOs never count, so they are
        /// never compared. Dupes take part in matching like any other QSO, so the
        /// other station's QSOs are still checked against them.
        /// </summary>
        /// <param name="qsoList">one log's QSOs</param>
        internal void MarkDuplicates(List<QSO> qsoList)
        {
            // OrderBy is stable, so QSOs in the same minute keep their order in the file
            var groups = qsoList
                .Where(q => q.CountsForScore)
                .OrderBy(q => q.QSODateTime)
                .GroupBy(q => (q.ContactCall, q.Band));

            foreach (var group in groups)
            {
                QSO first = group.First();

                foreach (QSO dupe in group.Skip(1))
                {
                    first.QSOHasDupes = true;

                    // the reject report lists the QSO that counts with each dupe
                    dupe.FirstMatchingQSO = first;
                    dupe.HasBeenMatched = true;
                    dupe.IsDuplicateMatch = true;
                }
            }
        }

        /// <summary>
        /// CWOpen
        /// See if the contact name is incorrect. Sometimes a person
        /// will send different names on different QSOS. Find out what
        /// the predominate name they used is.
        /// </summary>
        /// <param name="qso"></param>
        internal void MarkIncorrectContactNames(QSO qso)
        {
            Tuple<string, int> majorityName = new Tuple<string, int>("", 1);

            // get list of name tuples
            var names = logAnalyzer.NameDictionary[qso.ContactCall];

            if (names.Count <= 1)
            { return; }
            else
            {
                majorityName = names.Aggregate((i1, i2) => i1.Item2 > i2.Item2 ? i1 : i2);
            }

            if (qso.ContactName == majorityName.Item1)
            {
                return;
            }

            qso.IncorrectValueMessage = qso.ContactName + " --> " + majorityName.Item1;
            qso.IsIncorrectContactName = true;
        }

        /// <summary>
        /// Start trying to match up QSOS. Start with a search for a matching qso
        /// using all parameters. If that fails search by reducing parameters until 
        /// a match is found or the call is determined to be busted. Use IEnumerable
        /// for performance, .ToList() is expensive so don't use it unless something
        /// has been returned.
        /// </summary>
        /// <param name="qso"></param>
        internal void FindCWOpenMatchingQsos(QSO qso)
        {
            IEnumerable<QSO> enumerable;
            List<QSO> matches;
            IEnumerable<ContestLog> contestLogs;

            // all logs with this operator call sign in them
            if (logAnalyzer.CallDictionary.ContainsKey(qso.OperatorCall))
            {
                contestLogs = logAnalyzer.CallDictionary[qso.OperatorCall];
            }
            else if (logAnalyzer.LogsOwnedBy(qso.ContactCall).Count > 0)
            {
                // no log has a QSO with me, but the station I logged sent one: it
                // is searched (and the QSO is not in it)
                contestLogs = logAnalyzer.LogsOwnedBy(qso.ContactCall);
            }
            else
            {
                Console.WriteLine("FindCWOpenMatchingQsos - 1 : " + qso.OperatorCall);
                // i.e. JF2IWL made 3 qsos and those three got in the CallDictionary
                // pointing at JF2IWL. However none of the 3 sent in a log so JF2IWL 
                // does not appear in the CallDictionary as there are no logs that
                // have a QSO for him so check the bad call list
                switch (logAnalyzer.CheckBadCallList(qso))
                {
                    case false:
                        qso.IsUniqueCall = true;
                        qso.HasBeenMatched = true;
                        break;
                    default:
                        qso.CallIsBusted = true;
                        qso.HasBeenMatched = true;
                        break;
                }
                return;
            }


            // if there is only one log this call is in, and the station sent no log
            // of its own, then it is unique; a station that sent a log is checked against it
            if (logAnalyzer.CallDictionary[qso.ContactCall].Count == 1 && logAnalyzer.LogsOwnedBy(qso.ContactCall).Count == 0)
            {
                switch (logAnalyzer.CheckBadCallList(qso))
                {
                    case false:
                        qso.IsUniqueCall = true;
                        qso.HasBeenMatched = true;
                        break;
                    default:
                        qso.CallIsBusted = true;
                        qso.HasBeenMatched = true;
                        break;
                }
                return;
            }

            // there is no matching log for this call so we give him the qso
            // maybe should see if anyone else worked him?
            if (logAnalyzer.LogsOwnedBy(qso.ContactCall).Count == 0)
            {
                switch (logAnalyzer.CheckBadCallList(qso))
                {
                    case false:
                        qso.IsUniqueCall = true;
                        qso.HasBeenMatched = true;
                        break;
                    default:
                        qso.CallIsBusted = true;
                        qso.HasBeenMatched = true;
                        break;
                }

                qso.NoMatchingLog = true;
                return;
            }

            // no reason to process if it already has a match
            if (qso.HasBeenMatched)
            {
                return;
            }

            // the QSOs that could be the other side of this one, found once by looking
            // the call up in each log; every search level below filters this list
            List<QSO> qsosFlattened = logAnalyzer.FindOtherSideQSOs(contestLogs, qso);

            enumerable = logAnalyzer.FullParameterSearch(qsosFlattened, qso);

            // if the qso has been matched at any previous level we don't need to continue
            if (qso.HasBeenMatched)
            {
                return;
            }

            matches = enumerable.ToList();

            switch (matches.Count)
            {
                case 0:
                    logAnalyzer.LastChanceMatch(qso);
                    return;
                case 1:
                    // for now don't penalize for time mismatch since everything else is correct
                    qso.MatchingQSO = matches[0];
                    matches[0].MatchingQSO = qso;

                    qso.HasBeenMatched = true;
                    matches[0].HasBeenMatched = true;
                    return;
                default:
                    // duplicate incorrect QSOs - could this ever happen this deeply into the search?
                    break;
            }
        }


        /// <summary>
        /// The candidates that aren't the exact match (calls, names, both serial
        /// numbers, band and time) of another of this log's QSOs with the same
        /// station. A station that logged a contact twice has one QSO with no exact
        /// match; the looser searches must not pair it with the other side of its
        /// second QSO and judge that QSO against the wrong serial number (K5ZD's
        /// 2309 QSO took N3RD's 2313 QSO, which matches K5ZD's 2313 QSO exactly,
        /// and rejected it; 2026-12-20, after 3.0.20).
        /// </summary>
        /// <param name="candidates">the possible other sides of the QSO</param>
        /// <param name="qso"></param>
        /// <returns></returns>
        internal IEnumerable<QSO> NotExactlyMatchedElsewhere(IEnumerable<QSO> candidates, QSO qso)
        {
            if (qso.ParentLog == null || !qso.ParentLog.QSODictionary.TryGetValue(qso.ContactCall, out List<QSO> mine))
            {
                return candidates;
            }

            List<QSO> myOthers = mine.Where(m => m != qso).ToList();

            if (myOthers.Count == 0)
            {
                return candidates;
            }

            return candidates.Where(c => !RefineCWOpenMatch(myOthers, c, 1).Any()).ToList();
        }

        /// <summary>
        /// Remove the serial number check. If we get a hit then one or both
        /// serial numbers are incorrect.
        /// </summary>
        /// <param name="qsos"></param>
        /// <param name="qso"></param>
        /// <returns></returns>
        internal List<QSO> SearchWithoutSerialNumber(IEnumerable<QSO> qsos, QSO qso)
        {
            IEnumerable<QSO> enumerable;
            List<QSO> matches;
            int searchLevel = 2;

            enumerable = RefineCWOpenMatch(qsos, qso, searchLevel);

            matches = enumerable.ToList();

            switch (matches.Count)
            {
                case 0:
                    // search without name
                    matches = SearchWithoutNames(qsos, qso);
                    return matches;
                case 1:
                    qso.MatchingQSO = matches[0];
                    matches[0].MatchingQSO = qso;

                    qso.HasBeenMatched = true;
                    matches[0].HasBeenMatched = true;

                    // determine which serial number(s) are incorrect
                    // if already flagged for error don't change status
                    if (matches[0].Status != QSOStatus.InvalidQSO && matches[0].ReceivedSerialNumber != qso.SentSerialNumber)
                    {
                        matches[0].IsIncorrectSerialNumber = true;
                        matches[0].IncorrectValueMessage = $"{matches[0].ReceivedSerialNumber} --> {qso.SentSerialNumber}";
                    }

                    if (qso.Status != QSOStatus.InvalidQSO && qso.ReceivedSerialNumber != matches[0].SentSerialNumber)
                    {
                        qso.IsIncorrectSerialNumber = true;
                        qso.IncorrectValueMessage = $"{qso.ReceivedSerialNumber} --> {matches[0].SentSerialNumber}";
                    }
                    return matches;
                default:
                    // several QSOs in the other log fit: check each one's copy of my serial,
                    // and mine against all of them
                    qso.MatchingQSO = matches[0];
                    qso.HasBeenMatched = true;

                    foreach (QSO matchQSO in matches)
                    {
                        matchQSO.MatchingQSO = qso;
                        matchQSO.HasBeenMatched = true;

                        // as for one match: a QSO already rejected keeps its reason
                        if (matchQSO.Status != QSOStatus.InvalidQSO && matchQSO.ReceivedSerialNumber != qso.SentSerialNumber)
                        {
                            matchQSO.IsIncorrectSerialNumber = true;
                            matchQSO.IncorrectValueMessage = $"{matchQSO.ReceivedSerialNumber} --> {qso.SentSerialNumber}";
                        }
                    }

                    // my received serial is wrong only if none of them sent it (until 3.0.10
                    // the loop cleared the rejection as soon as it had made it, so mine was
                    // never rejected here)
                    if (qso.Status != QSOStatus.InvalidQSO && !matches.Any(m => m.SentSerialNumber == qso.ReceivedSerialNumber))
                    {
                        qso.IsIncorrectSerialNumber = true;
                        qso.IncorrectValueMessage = $"{qso.ReceivedSerialNumber} --> {matches[0].SentSerialNumber}";
                    }
                    return matches;
            }
        }

        /// <summary>
        /// Search with the name component removed. Maybe one copied the name
        /// incorrectly.
        /// </summary>
        /// <param name="qsos"></param>
        /// <param name="qso"></param>
        /// <returns></returns>
        private List<QSO> SearchWithoutNames(IEnumerable<QSO> qsos, QSO qso)
        {
            IEnumerable<QSO> enumerable;
            List<QSO> matches;
            int searchLevel = 3;

            enumerable = RefineCWOpenMatch(qsos, qso, searchLevel); //.ToList();

            matches = enumerable.ToList();

            switch (matches.Count)
            {
                case 0:
                    // search without band
                    matches = logAnalyzer.SearchWithoutBand(qsos, qso);
                    return matches;
                case 1:
                    qso.MatchingQSO = matches[0];
                    matches[0].MatchingQSO = qso;

                    qso.HasBeenMatched = true;
                    matches[0].HasBeenMatched = true;

                    if (qso.Status != QSOStatus.InvalidQSO)
                    {
                        qso.IsIncorrectContactName = true;
                        qso.IncorrectValueMessage = $"{qso.ContactName} --> {matches[0].OperatorName}";
                    }
                    return matches;
                default:
                    // several QSOs in the other log agree on the serials, band and time, and
                    // none has the name I logged: treated like one match. Until 3.0.10 the
                    // loop below tested qso.HasBeenMatched just after setting it, so it never
                    // ran and my QSO kept its credit. The other log's QSOs aren't marked as
                    // dupes here: CW Open dupes are marked after matching (MarkDuplicates).
                    qso.MatchingQSO = matches[0];
                    qso.HasBeenMatched = true;

                    foreach (QSO matchQSO in matches)
                    {
                        matchQSO.MatchingQSO = qso;
                        matchQSO.HasBeenMatched = true;
                    }

                    if (qso.Status != QSOStatus.InvalidQSO)
                    {
                        qso.IsIncorrectContactName = true;
                        qso.IncorrectValueMessage = $"{qso.ContactName} --> {matches[0].OperatorName}";
                    }
                    return matches;
            }
        }

        /// <summary>
        /// Do a search through the qsos collection depending on the parameters sent in.
        /// We already know the operator and contact calls match.
        /// </summary>
        /// <param name="contestLogs"></param>
        /// <param name="qso"></param>
        /// <returns></returns>
        internal IEnumerable<QSO> RefineCWOpenMatch(IEnumerable<QSO> qsos, QSO qso, int queryLevel)
        {
            IEnumerable<QSO> matches;

            switch (queryLevel)
            {
                case 1: // exact match - does an entry in qsos match the qso 
                    matches = qsos
                   .Where(y => y.OperatorName == qso.ContactName &&
                   y.SentSerialNumber == qso.ReceivedSerialNumber &&
                   y.ReceivedSerialNumber == qso.SentSerialNumber &&
                   y.Band == qso.Band &&
                   Math.Abs(y.QSODateTime.Subtract(qso.QSODateTime).TotalMinutes) <= TimeInterval);
                    return matches;
                case 2:
                    // catch incorrect serial number
                    matches = qsos
                    .Where(y => y.OperatorName == qso.ContactName &&
                    y.Band == qso.Band &&
                    Math.Abs(y.QSODateTime.Subtract(qso.QSODateTime).TotalMinutes) <= TimeInterval);
                    return matches;
                case 3:
                    // incorrect name
                    matches = qsos
                    .Where(y => y.SentSerialNumber == qso.ReceivedSerialNumber &&
                    y.ReceivedSerialNumber == qso.SentSerialNumber &&
                    y.Band == qso.Band &&
                    Math.Abs(y.QSODateTime.Subtract(qso.QSODateTime).TotalMinutes) <= TimeInterval);
                    return matches;
                case 4:
                    // incorrect band
                    matches = qsos
                   .Where(y => y.OperatorName == qso.ContactName &&
                   y.SentSerialNumber == qso.ReceivedSerialNumber &&
                   y.ReceivedSerialNumber == qso.SentSerialNumber &&
                   Math.Abs(y.QSODateTime.Subtract(qso.QSODateTime).TotalMinutes) <= TimeInterval);
                    return matches;
                case 5:
                    // incorrect time
                    matches = qsos
                    .Where(y => y.OperatorName == qso.ContactName &&
                    y.SentSerialNumber == qso.ReceivedSerialNumber &&
                    y.ReceivedSerialNumber == qso.SentSerialNumber &&
                    y.Band == qso.Band);
                    return matches;
                case 6:
                    matches = qsos
                    .Where(y => y.OperatorName == qso.ContactName &&
                    y.SentSerialNumber == qso.ReceivedSerialNumber &&
                    y.ReceivedSerialNumber == qso.SentSerialNumber &&
                    y.Band == qso.Band &&
                    Math.Abs(y.QSODateTime.Subtract(qso.QSODateTime).TotalMinutes) <= TimeInterval);
                    return matches;
                default:
                    Console.WriteLine("Failed search: " + qso.RawQSO);
                    return new List<QSO>();

            }
        }

        /// <summary>
        /// Check the 10 previous QSOs
        /// </summary>
        /// <param name="qso">QSO</param>
        /// <param name="contestLog">ContestLog</param>
        /// <param name="frequency">string</param>
        /// <returns>double</returns>
        internal double InspectPreviousQSOsForFrequency(QSO qso, ContestLog contestLog, string frequency)
        {
            double qsoPoints = 0;

            foreach (QSO previousQSO in LogAnalyzer.StepsBack(qso, contestLog.QSOCollection))
            {
                if (previousQSO != null)
                {
                    if (previousQSO.IsIncorrectBand == true)
                    {
                        qsoPoints -= 1;
                    }

                    frequency = previousQSO.Frequency;

                    if (logAnalyzer.UsesRigControl(frequency))
                    {
                        qsoPoints += 1;
                    }
                    else
                    {
                        qsoPoints -= 1;
                    }

                    if (previousQSO.Band == qso.Band)
                    {
                        qsoPoints += 1;
                    }
                    else
                    {
                        qsoPoints -= 1;
                    }

                    qso = previousQSO;
                }
                else
                {
                    // extra half point because he just ended and more likely to be correct
                    qsoPoints += 1.5;
                }
            }

            return qsoPoints;
        }

        /// <summary>
        /// Check the 10 next QSOs
        /// </summary>
        /// <param name="qso">QSO</param>
        /// <param name="contestLog">ContestLog</param>
        /// <param name="frequency">string</param>
        /// <returns>double</returns>
        internal double InspectNextQSOsForFrequency(QSO qso, ContestLog contestLog, string frequency)
        {
            double qsoPoints = 0;

            foreach (QSO nextQSO in LogAnalyzer.StepsForward(qso, contestLog.QSOCollection))
            {
                if (nextQSO != null)
                {
                    if (nextQSO.IsIncorrectBand == true)
                    {
                        qsoPoints -= 1;
                    }

                    frequency = nextQSO.Frequency;

                    if (logAnalyzer.UsesRigControl(frequency))
                    {
                        qsoPoints += 1;
                    }
                    else
                    {
                        qsoPoints -= 1;
                    }

                    if (nextQSO.Band == qso.Band)
                    {
                        qsoPoints += 1;
                    }
                    else
                    {
                        qsoPoints -= 1;
                    }

                    qso = nextQSO;
                }
                else
                {
                    // extra half point because he just ended working the contest and more likely to be correct
                    qsoPoints += 1.5;
                }
            }

            return qsoPoints;
        }

    } // end class
}
