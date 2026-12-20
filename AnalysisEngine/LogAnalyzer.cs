using System;
using System.Collections.Generic;
using System.Linq;
using W6OP.CallParser;

namespace W6OP.ContestLogAnalyzer
{
    public class LogAnalyzer
    {
        public delegate void ProgressUpdate(string value, string qsoCount, string validQsoCount, int progress);
        public event ProgressUpdate OnProgressUpdate;

        public ContestName ActiveContest;
        private ILookup<string, string> _BadCallList;
        public ILookup<string, string> BadCallList { set => _BadCallList = value; }

        public CallLookUp CallLookUp;

        /// <summary>
        /// Dictionary of all calls in all the logs as keys.
        /// The values are a list of all logs those calls are in.
        /// This almost quadruples lookup performance.
        /// </summary>
        public Dictionary<string, List<ContestLog>> CallDictionary;
        public Dictionary<string, List<Tuple<string, int>>> NameDictionary;
        public List<ContestLog> ContestLogList;

        /// <summary>
        /// The logs in ContestLogList by their owner's call sign, in list order.
        /// Built at the start of PreAnalyzeContestLogs().
        /// </summary>
        private Dictionary<string, List<ContestLog>> logsByOwner = new Dictionary<string, List<ContestLog>>();
        private static readonly List<ContestLog> NoLogs = new List<ContestLog>();

        readonly HPQAnalyzer hpqAnalyzer;
        readonly CWOpenAnalyzer cwOpenAnalyzer;

        /// <summary>
        /// Default constructor.
        /// </summary>
        public LogAnalyzer()
        {
            hpqAnalyzer = new HPQAnalyzer(this);
            cwOpenAnalyzer = new CWOpenAnalyzer(this);
        }

        #region Common Code

        /// <summary>
        /// Start processing individual logs.
        /// Find all of the logs that have the log owners call sign in them.
        /// Find all the logs that do not have a reference to this log.
        /// Now each log is self contained and can be operated on without opening other files.
        /// </summary>

        /// <summary>
        /// At this point we have already marked duplicate QSOs as invalid and
        /// any in the wrong or those with an incorrect call sign format invalid
        /// any QSOs where the op name or call sign doesn't match have been maked invalid
        /// 
        /// Open first log.
        /// look at first QSO.
        /// Do we already have a reference to it in our matching log collection, may have multiple
        /// if we have multiple, check band and sent?
        /// If it is in our matching collection, look in the log it belongs to for sent/recv. S/N, Band, etc - did we already do this?
        /// Does it show up in any other logs? Good check to see if it is a valid callsign
        /// Build a collection of totaly unique calls
        /// </summary>
        /// <param name="contestLogList"></param>
        /// <param name="callDictionary"></param>
        /// <param name="bandlDictionary"></param>
        public void PreAnalyzeContestLogs(List<ContestLog> contestLogList, Dictionary<string, List<ContestLog>> callDictionary, Dictionary<string, List<Tuple<string, int>>> nameDictionary)
        {
            CallDictionary = callDictionary;
            NameDictionary = nameDictionary;
            ContestLogList = contestLogList;

            logsByOwner = new Dictionary<string, List<ContestLog>>();
            foreach (ContestLog contestLog in contestLogList)
            {
                if (contestLog.LogOwner == null)
                {
                    continue;
                }

                if (!logsByOwner.TryGetValue(contestLog.LogOwner, out List<ContestLog> owned))
                {
                    owned = new List<ContestLog>();
                    logsByOwner.Add(contestLog.LogOwner, owned);
                }

                owned.Add(contestLog);
            }

            if (ActiveContest == ContestName.HQP)
            {
                MarkHQPOutsideContestPeriod(contestLogList);

                // settle the entity of every QSO that logged a grid before any matching,
                // because matching compares entities across logs
                foreach (ContestLog contestLog in contestLogList)
                {
                    foreach (QSO qso in contestLog.QSOCollection)
                    {
                        if (!string.IsNullOrEmpty(qso.ContactGrid))
                        {
                            hpqAnalyzer.SetEntityFromGrid(qso);

                            // a US or Canadian contact whose state or province still isn't known
                            // can't be checked or given a multiplier, so it is rejected
                            // (rule confirmed 2026-12-09); not when the QRZ.com lookup failed, as
                            // the state is then unknown only because QRZ.com couldn't be asked
                            // (it keeps its points but earns no multiplier, and Log status says so)
                            if (qso.ContactLocationUnknown && !qso.ContactQrzLookupFailed && qso.Status == QSOStatus.ValidQSO)
                            {
                                qso.Status = QSOStatus.InvalidQSO;
                                qso.ReasonRejected = RejectReason.NoStateForGrid;
                            }
                        }
                    }
                }
            }

            List<QSO> qsoList = new List<QSO>();
            string call = null;
            int progress = 0;
            int validQsoCount;

            // Display the label
            OnProgressUpdate?.Invoke("1", "", "", 0);

            try
            {
                foreach (ContestLog contestLog in contestLogList)
                {
                    call = contestLog.LogOwner;

                    progress++;

                    if (!contestLog.IsCheckLog && contestLog.IsValidLog)
                    {
                        qsoList = contestLog.QSOCollection;

                        MarkIncorrectOperatorCallSigns(qsoList, call);

                        if (ActiveContest == ContestName.HQP)
                        {
                            hpqAnalyzer.MarkIncorrectSentEntity(qsoList);
                            hpqAnalyzer.MarkDuplicates(qsoList);
                        }

                        foreach (QSO qso in qsoList)
                        {
                            if (qso.Status == QSOStatus.ValidQSO)
                            {
                                switch (ActiveContest)
                                {
                                    case ContestName.CW_OPEN:
                                        cwOpenAnalyzer.MarkIncorrectContactNames(qso);
                                        if (qso.Status == QSOStatus.ValidQSO)
                                        {
                                            cwOpenAnalyzer.FindCWOpenMatchingQsos(qso);
                                            MarkWrongCallDesignator(qso);
                                        }
                                        break;
                                    case ContestName.HQP:
                                        CheckHQPQso(qso);
                                        break;
                                }
                            }
                        }

                        validQsoCount = contestLog.QSOCollection.Where(q => q.CountsForScore).Count();

#if DEBUG
                        if (contestLog.LogOwner == "AH6KO")
                        {
                          var  invalidQsos = contestLog.QSOCollection.Where(q => q.Status == QSOStatus.InvalidQSO).ToList();
                        }
#endif

                        // ReportProgress with Callsign
                        OnProgressUpdate?.Invoke(call, contestLog.QSOCollection.Count.ToString(), validQsoCount.ToString(), progress);
                    }
                }

                if (ActiveContest == ContestName.HQP)
                {
                    // a set of dupes whose kept QSO was rejected for another reason is
                    // scored with its next QSO that passes; done once every log has been
                    // checked, because checking one log can reject a QSO in another
                    foreach (ContestLog contestLog in contestLogList)
                    {
                        if (!contestLog.IsCheckLog && contestLog.IsValidLog)
                        {
                            hpqAnalyzer.PromoteDuplicates(contestLog.QSOCollection, CheckHQPQso);
                        }
                    }
                }

                if (ActiveContest == ContestName.CW_OPEN)
                {
                    // matching a QSO can reject a QSO in the other station's log, so
                    // dupes are marked once every log has been matched
                    foreach (ContestLog contestLog in contestLogList)
                    {
                        if (!contestLog.IsCheckLog && contestLog.IsValidLog)
                        {
                            cwOpenAnalyzer.MarkDuplicates(contestLog.QSOCollection);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                OnProgressUpdate?.Invoke("Error" + ex.Message, "", "", 0);
            }
        }

        /// <summary>
        /// Calls are matched without what follows or precedes their "/", so W1AW/KH
        /// finds W1AW/KH6's log. Once a QSO is matched, that part must be the same
        /// as the other station sent (KH6/W1AW and W1AW/KH6 are the same; /P, /M,
        /// /QRP and the like are dropped when the call is read). If it isn't, the
        /// call was copied wrong and this QSO is rejected as busted; the other
        /// station logged the call correctly and keeps its QSO.
        /// </summary>
        internal void MarkWrongCallDesignator(QSO qso)
        {
            QSO theirs = qso.MatchingQSO;

            // a last chance match pairs different calls; that is judged there
            if (qso.Status != QSOStatus.ValidQSO || theirs == null || theirs.OperatorCall != qso.ContactCall || IsMultiStationVariant(qso))
            {
                return;
            }

            string logged = CallDesignator(qso.ContactPrefix, qso.ContactSuffix);
            string sent = CallDesignator(theirs.OperatorPrefix, theirs.OperatorSuffix);

            if (!string.Equals(logged, sent, StringComparison.OrdinalIgnoreCase))
            {
                string[] fields = (theirs.RawQSO ?? string.Empty).Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                string sentCall = fields.Length > 5 ? fields[5].ToUpperInvariant() : theirs.OperatorCall;

                qso.CallIsBusted = true;
                qso.IncorrectValueMessage = $"{qso.ContactCallAsLogged} --> {sentCall}";
            }
        }

        /// <summary>
        /// HQP, before the entity check and matching: when the station logged sent a
        /// log, the part of the call after or before its "/" must be one the station
        /// used, on its CALLSIGN: line or in its QSOs. W1AW/KH7, W1AW/7 or W1AW
        /// alone when W1AW only signed W1AW/KH6 is busted, even when its log is a
        /// check log that doesn't hold the QSO. The exception is a call-area suffix
        /// (W1AW/7) with a location outside Hawai'i: that is another station, with
        /// no log, and the QSO counts. Returns true when the QSO is settled (busted,
        /// or another station) and no other check is needed.
        /// </summary>
        internal bool MarkCallDesignatorNotUsed(QSO qso)
        {
            List<ContestLog> owned = LogsOwnedBy(qso.ContactCall);

            if (owned.Count == 0)
            {
                return false;
            }

            HashSet<string> used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ContestLog log in owned)
            {
                if (log.LogHeader != null)
                {
                    used.Add(CallDesignator(log.LogHeader.OperatorPrefix, log.LogHeader.OperatorSuffix));
                }

                foreach (QSO sent in log.QSOCollection)
                {
                    used.Add(CallDesignator(sent.OperatorPrefix, sent.OperatorSuffix));
                }
            }

            if (used.Contains(CallDesignator(qso.ContactPrefix, qso.ContactSuffix)))
            {
                return false;
            }

            string loggedCall = string.IsNullOrEmpty(qso.ContactCallAsLogged) ? qso.ContactCall : qso.ContactCallAsLogged;
            string signedCall = owned[0].LogHeader?.CallSignAsSent ?? qso.ContactCall;

            // the same call in another call area (W1AW/7) that sent a location outside
            // Hawai'i (OR) is another station: W1AW operated from several states in
            // 2026. It sent no log, so it gets the QSO. With a Hawai'i district it
            // can't be in that call area, so it is the station's call copied wrong,
            // except for a call on the air as several stations (below).
            if (IsCallAreaCall(loggedCall) && !Enum.IsDefined(typeof(HQPMults), qso.ContactEntity ?? string.Empty))
            {
                qso.NoMatchingLog = true;
                qso.HasBeenMatched = true;
                return true;
            }

            // W1AW, W1AW/7 and W1AW/KH7 are good calls (manager, 2026-12-15): the
            // location and the other station's log are checked as usual
            if (IsMultiStationVariant(qso))
            {
                return false;
            }

            qso.CallIsBusted = true;
            qso.IncorrectValueMessage = $"{loggedCall} --> {signedCall}";
            return true;
        }

        /// <summary>
        /// A call followed by a single call-area digit, as logged (W1AW/7).
        /// ParseCallSign drops that digit, so it is read from the call as logged.
        /// </summary>
        private static bool IsCallAreaCall(string call)
        {
            int slash = call.IndexOf('/');
            return slash > 0 && slash == call.Length - 2 && char.IsDigit(call[call.Length - 1]);
        }

        /// <summary>
        /// The part of a call before or after its "/" (KH6 in KH6/W1AW or W1AW/KH6),
        /// or empty when it has none. KH7 is read as KH6: KH7 covers all of Hawai'i,
        /// not only Kure (contest manager, 2026-12-15).
        /// </summary>
        private static string CallDesignator(string prefix, string suffix)
        {
            string designator = (string.IsNullOrEmpty(prefix) ? suffix : prefix) ?? string.Empty;
            return string.Equals(designator, "KH7", StringComparison.OrdinalIgnoreCase) ? "KH6" : designator;
        }

        /// <summary>
        /// Calls that were on the air as several stations at once, in Hawai'i and on
        /// the mainland. In 2026 W1AW ran stations as W1AW/KH6 (LHN and MAU), W1AW/7
        /// and plain W1AW; the contest manager ruled (2026-12-15) that W1AW, W1AW/7,
        /// W1AW/KH7 and W1AW/KH6 are all good calls.
        /// </summary>
        private static readonly HashSet<string> MultiStationCalls = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "W1AW" };

        /// <summary>
        /// A QSO with one of the MultiStationCalls logged in one of its good forms:
        /// the call alone, with a call-area digit (W1AW/7), or with a Hawai'i
        /// designator (W1AW/KH6, W1AW/KH7, KH6/W1AW). Such a call is never busted for
        /// its portable part, by the station's own log or by the bad call list; the
        /// location and the other station's log are checked as usual. Anything else
        /// (W1AW/KH) is checked as before.
        /// </summary>
        /// <summary>
        /// For the location check: which of a multi-station call's stations a QSO
        /// was with, as far as the call shows. A call-area form (W1AW/7) is its own
        /// station ("/7"); the call alone and its Hawai'i forms are one group ("HI"),
        /// since QSOs logged as plain W1AW went to the Hawai'i stations' runs. Any
        /// other call gives an empty string: all its QSOs are one station.
        /// </summary>
        internal static string MultiStationGroup(string contactCall, string contactCallAsLogged)
        {
            if (contactCall == null || !MultiStationCalls.Contains(contactCall))
            {
                return string.Empty;
            }

            string logged = string.IsNullOrEmpty(contactCallAsLogged) ? contactCall : contactCallAsLogged;
            return IsCallAreaCall(logged) ? logged.Substring(logged.Length - 2) : "HI";
        }

        private static bool IsMultiStationVariant(QSO qso)
        {
            if (qso.ContactCall == null || !MultiStationCalls.Contains(qso.ContactCall))
            {
                return false;
            }

            string logged = string.IsNullOrEmpty(qso.ContactCallAsLogged) ? qso.ContactCall : qso.ContactCallAsLogged;

            if (!logged.Contains("/") || IsCallAreaCall(logged))
            {
                return true;
            }

            return CallDesignator(qso.ContactPrefix, qso.ContactSuffix).Equals("KH6", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// HQP: the checks made on a QSO that is still valid once the log's dupes
        /// are marked: the call's portable part against the station's own log, the
        /// entity logged for the other station, then the other
        /// station's log (not in log, busted call, bad call list, unique call).
        /// </summary>
        private void CheckHQPQso(QSO qso)
        {
            // a call signed in a way the station never used (W1AW/KH7 for W1AW/KH6)
            // is busted whatever district was logged; checked first so the reject
            // report gives the call, not the district, as the reason. W1AW/7 with
            // a mainland location is another station and counts.
            if (MarkCallDesignatorNotUsed(qso))
            {
                return;
            }

            hpqAnalyzer.MarkIncorrectContactEntities(qso);
            if (qso.Status == QSOStatus.ValidQSO)
            {
                hpqAnalyzer.FindHQPMatchingQsos(qso);
                MarkWrongCallDesignator(qso);
            }

            // a unique call that sent a grid and isn't on QRZ.com may be
            // busted: it is scored, and listed on the Review report
            if (qso.Status == QSOStatus.ValidQSO && qso.IsUniqueCall && qso.ContactNotOnQrz)
            {
                qso.Status = QSOStatus.ReviewQSO;
                qso.ReasonRejected = RejectReason.UniqueCallNotOnQrz;
            }
        }

        /// <summary>
        /// HQP rule 1: the contest runs 36 hours, 1600 UTC Saturday to 0359 UTC Monday.
        /// Which weekend is taken from the logs (HQPContestPeriodFromLogs()), so a
        /// log whose dates differ from the majority (a wrong date, or a clock a day
        /// off) has those QSOs rejected, whatever weekend the contest is held.
        /// Check logs are marked too, because they are used for matching.
        /// </summary>
        private void MarkHQPOutsideContestPeriod(List<ContestLog> contestLogList)
        {
            if (!HQPContestPeriodFromLogs(contestLogList, out DateTime start, out DateTime end))
            {
                // no readable QSO date in any log, so there is nothing to compare with
                return;
            }

            foreach (ContestLog contestLog in contestLogList)
            {
                foreach (QSO qso in contestLog.QSOCollection)
                {
                    // a date or time that can't be read is outside the period too
                    if (qso.Status == QSOStatus.ValidQSO && (qso.QSODateTime < start || qso.QSODateTime > end))
                    {
                        qso.Status = QSOStatus.InvalidQSO;
                        qso.ReasonRejected = RejectReason.OutsideContestPeriod;
                    }
                }
            }
        }

        /// <summary>
        /// The HQP contest period the logs agree on. Each log votes for the contest
        /// weekend most of its valid QSOs fall in; the weekend most logs vote for
        /// wins (then the one with more QSOs, then the earlier one). The period is
        /// 1600 UTC that Saturday to 0359 UTC the Monday.
        /// </summary>
        /// <returns>False if no log has a readable QSO date.</returns>
        public static bool HQPContestPeriodFromLogs(IEnumerable<ContestLog> contestLogs, out DateTime start, out DateTime end)
        {
            Dictionary<DateTime, (int Logs, int QSOs)> votes = new Dictionary<DateTime, (int Logs, int QSOs)>();

            foreach (ContestLog contestLog in contestLogs)
            {
                var weekend = contestLog.QSOCollection
                    .Where(q => q.Status == QSOStatus.ValidQSO && q.QSODateTime >= EarliestReadableDate)
                    .GroupBy(q => HQPWeekendStart(q.QSODateTime))
                    .OrderByDescending(g => g.Count())
                    .ThenBy(g => g.Key)
                    .FirstOrDefault();

                if (weekend == null)
                {
                    continue;
                }

                votes.TryGetValue(weekend.Key, out (int Logs, int QSOs) count);
                votes[weekend.Key] = (count.Logs + 1, count.QSOs + weekend.Count());
            }

            if (votes.Count == 0)
            {
                start = DateTime.MinValue;
                end = DateTime.MaxValue;
                return false;
            }

            start = votes
                .OrderByDescending(v => v.Value.Logs)
                .ThenByDescending(v => v.Value.QSOs)
                .ThenBy(v => v.Key)
                .First().Key;
            end = start.AddHours(36).AddMinutes(-1);
            return true;
        }

        // QSO dates before this are taken as unreadable, not as a contest weekend
        private static readonly DateTime EarliestReadableDate = new DateTime(1900, 1, 1);

        /// <summary>
        /// The start (1600 UTC Saturday) of the contest weekend a time falls in:
        /// the last Saturday 1600 UTC at or before it. A time after 0359 UTC Monday
        /// still gives that weekend; it is simply outside the period.
        /// </summary>
        public static DateTime HQPWeekendStart(DateTime time)
        {
            DateTime shifted = time.AddHours(-16);
            int daysBack = ((int)shifted.DayOfWeek - (int)DayOfWeek.Saturday + 7) % 7;
            return shifted.Date.AddDays(-daysBack).AddHours(16);
        }

        /// <summary>
        /// See if the call is in the Good/Bad call list.
        /// These are calls known by experience to get busted.
        /// The call is looked up as logged first (W1QW/KH6), then without its
        /// prefix or suffix (W1QW), so a list entry can be written either way.
        /// </summary>
        /// <param name="qso"></param>
        /// <returns></returns>
        internal bool CheckBadCallList(QSO qso)
        {
            // a good form of a call on the air as several stations (W1AW/KH7) is not
            // busted even when the list has it (the 2026 list does)
            if (_BadCallList != null && qso.ContactCall != null && !IsMultiStationVariant(qso))
            {
                // look the call up directly; a call that is not listed gives an empty list
                string correctCall = (string.IsNullOrEmpty(qso.ContactCallAsLogged) ? null : _BadCallList[qso.ContactCallAsLogged].FirstOrDefault())
                    ?? _BadCallList[qso.ContactCall].FirstOrDefault();

                if (correctCall != null)
                {
                    qso.Status = QSOStatus.InvalidQSO;
                    qso.CallIsBusted = true;
                    qso.BustedCallGuess = correctCall;
                    qso.ReasonRejected = RejectReason.BustedCallSign;

                    // the reject report prints this after "the call may be busted:"
                    if (string.IsNullOrEmpty(qso.IncorrectValueMessage))
                    {
                        qso.IncorrectValueMessage = (string.IsNullOrEmpty(qso.ContactCallAsLogged) ? qso.ContactCall : qso.ContactCallAsLogged) + " --> " + correctCall;
                    }

                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The logs whose owner is this call (usually one, none if the station
        /// sent no log), in ContestLogList order.
        /// </summary>
        /// <param name="call"></param>
        /// <returns></returns>
        internal List<ContestLog> LogsOwnedBy(string call)
        {
            return call != null && logsByOwner.TryGetValue(call, out List<ContestLog> owned) ? owned : NoLogs;
        }

        /// <summary>
        /// The QSOs, in the logs given, that could be the other side of this QSO:
        /// those with this QSO's operator as the contact and its contact as the
        /// operator. The logs are searched in order and each log's QSOs are found
        /// by looking the call up in its QSODictionary.
        /// </summary>
        /// <param name="contestLogs">the logs that worked this QSO's operator (CallDictionary)</param>
        /// <param name="qso"></param>
        /// <returns></returns>
        internal List<QSO> FindOtherSideQSOs(IEnumerable<ContestLog> contestLogs, QSO qso)
        {
            List<QSO> found = new List<QSO>();

            foreach (ContestLog contestLog in contestLogs)
            {
                if (contestLog.QSODictionary.TryGetValue(qso.OperatorCall, out List<QSO> qsos))
                {
                    foreach (QSO other in qsos)
                    {
                        if (other.ContactCall == qso.OperatorCall && other.OperatorCall == qso.ContactCall)
                        {
                            found.Add(other);
                        }
                    }
                }
            }

            return found;
        }

        /// <summary>
        /// The 10 steps the band and mode fault checks take back through the log
        /// from this QSO, one QSO per step. A step is null while there is nothing
        /// before the QSO; once the first QSO of the log is reached, the remaining
        /// steps repeat it (the checks have always worked this way).
        /// </summary>
        /// <param name="qso"></param>
        /// <param name="qsoCollection">the QSO's log</param>
        /// <returns></returns>
        internal static QSO[] StepsBack(QSO qso, List<QSO> qsoCollection)
        {
            QSO[] steps = new QSO[10];
            int index = qsoCollection.IndexOf(qso);
            QSO previous = null;

            for (int step = 0; step < steps.Length; step++)
            {
                if (index > 0)
                {
                    index--;
                    previous = qsoCollection[index];
                }

                steps[step] = previous;
            }

            return steps;
        }

        /// <summary>
        /// The 10 steps the band and mode fault checks take forward through the log
        /// from this QSO, one QSO per step. A step is null once the end of the log
        /// is reached.
        /// </summary>
        /// <param name="qso"></param>
        /// <param name="qsoCollection">the QSO's log</param>
        /// <returns></returns>
        internal static QSO[] StepsForward(QSO qso, List<QSO> qsoCollection)
        {
            QSO[] steps = new QSO[10];
            int index = qsoCollection.IndexOf(qso);

            for (int step = 0; step < steps.Length; step++)
            {
                if (index >= 0 && index + 1 < qsoCollection.Count)
                {
                    index++;
                    steps[step] = qsoCollection[index];
                }
            }

            return steps;
        }

        /// <summary>
        /// Mark all QSOs where the operator call sign doesn't match the log call sign as invalid.
        /// This is very rare. Both calls are compared without their portable parts, so
        /// a QSO sending W1AW/KH6 in a log with CALLSIGN: W1AW is not marked.
        /// (Until 3.0.10 this set the flag to false, so nothing was ever marked.)
        /// </summary>
        /// <param name="qsoList"></param>
        /// <param name="call"></param>
        private void MarkIncorrectOperatorCallSigns(List<QSO> qsoList, string call)
        {
            foreach (QSO qso in qsoList.Where(q => q.OperatorCall != call && q.Status == QSOStatus.ValidQSO))
            {
                qso.IsIncorrectOperatorCall = true;
                qso.IncorrectValueMessage = $"{qso.OperatorCall} --> {call}";
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="qso"></param>
        /// <returns></returns>
        internal double DetermineBandFault(QSO qso)
        {
            ContestLog contestLog = qso.ParentLog;
            string frequency = qso.Frequency;
            double qsoPoints = 0;

            // bonus point for having rig control frequency
            if (UsesRigControl(frequency))
            {
                qsoPoints += 1;
                // if the log shows he was only on one band & rig control he wins
                if (contestLog.IsSingleBand)
                {
                    return 99.0;
                }
            }
            else
            {
                qsoPoints -= 1;
            }

            qsoPoints += cwOpenAnalyzer.InspectPreviousQSOsForFrequency(qso, contestLog, frequency);
            qsoPoints += cwOpenAnalyzer.InspectNextQSOsForFrequency(qso, contestLog, frequency);

            return qsoPoints;
        }

        /// <summary>
        /// Determine if the operator used rig control.
        /// </summary>
        /// <param name="frequency">string</param>
        /// <returns>bool</returns>
        internal bool UsesRigControl(string frequency)
        {
            string[] defaults = new string[] { "1800", "3500", "7000", "14000", "21000", "28000" };

            if (defaults.Contains(frequency))
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// for each contact call see if the first letter matches, then the second etc.
        /// until letters don't match
        /// </summary>
        /// <param name="qso"></param>
        /// <param name="matches"></param>
        internal void DetermineBustedCallFault(QSO qso, List<QSO> matches)
        {
            string operatorCall = qso.OperatorCall;
            bool matched = false;

            foreach (QSO matchQSO in matches)
            {
                int score = LevenshteinDistance.Compute(operatorCall, matchQSO.ContactCall);
                if (score == 1)
                {
                    matched = true;

                    qso.MatchingQSO = matchQSO;
                    matchQSO.MatchingQSO = qso;

                    qso.HasBeenMatched = true;
                    matchQSO.HasBeenMatched = true;

                    matchQSO.CallIsBusted = true;
                    matchQSO.IncorrectValueMessage = $"{matchQSO.ContactCall} --> {operatorCall}";
                    break;
                }
            }

            if (matched == false)
            {
                qso.HasBeenMatched = true;
                qso.CallIsBusted = true;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="qso"></param>
        internal void LastChanceMatch(QSO qso)
        {
            List<QSO> matches = new List<QSO>();
            IEnumerable<ContestLog> contestLogs;
            IEnumerable<KeyValuePair<string, List<QSO>>> qsos;
            IEnumerable<QSO> qsosFlattened = null;
            int queryLevel = 6;

            if (LogsOwnedBy(qso.ContactCall).Count != 0)
            {
                contestLogs = LogsOwnedBy(qso.ContactCall);

                if (contestLogs.Count() > 0)
                {
                    // the QSOs with my exact call were searched already; a busted call is
                    // one of the others (until 3.0.10 this left out the contact's own call)
                    qsos = contestLogs.SelectMany(z => z.QSODictionary).Where(x => x.Key != qso.OperatorCall);
                    qsosFlattened = qsos.SelectMany(x => x.Value);
                    if (ActiveContest == ContestName.CW_OPEN)
                    {
                        matches = cwOpenAnalyzer.RefineCWOpenMatch(qsosFlattened, qso, queryLevel).ToList();
                    } else
                    {
                        matches = hpqAnalyzer.RefineHQPMatch(qsosFlattened, qso, queryLevel).ToList();
                    }
                   
                    switch (matches.Count)
                    {
                        case 0:
                            //var q = 1;
                            break;
                        default:
                            DetermineBustedCallFault(qso, matches);
                            break;
                    }
                }
            }
        }

        internal List<QSO> FullParameterSearch(IEnumerable<QSO> qsos, QSO qso)
        {
            IEnumerable<QSO> matches = null;
            List<QSO> matchList;
            int queryLevel = 1;
            //int count = 0;

            switch (ActiveContest)
            {
                case ContestName.CW_OPEN:
                    matches = cwOpenAnalyzer.RefineCWOpenMatch(qsos, qso, queryLevel);
                    break;
                case ContestName.HQP:
                    matches = hpqAnalyzer.RefineHQPMatch(qsos, qso, queryLevel);
                    break;
            }

            matchList = matches.ToList();

            switch (matchList.Count)
            {
                case 0:
                    switch (ActiveContest)
                    {
                        case ContestName.CW_OPEN:
                            // match not found so lets search without serial number, but
                            // only among QSOs that aren't another QSO's exact match
                            matchList = cwOpenAnalyzer.SearchWithoutSerialNumber(cwOpenAnalyzer.NotExactlyMatchedElsewhere(qsos, qso), qso);
                            break;
                        default:
                            // match not found so lets widen the search
                            matchList = hpqAnalyzer.SearchWithoutEntity(qsos, qso, false);
                            break;
                    }
                           
                    return matchList;
                case 1:
                    // found one match so we mark both as matches and add matching QSO
                    qso.MatchingQSO = matchList[0];
                    matchList[0].MatchingQSO = qso;

                    qso.HasBeenMatched = true;
                    matchList[0].HasBeenMatched = true;
                    return matchList;
                default:
                    //Console.WriteLine("Dupe list - 1:" + qso.OperatorCall);
                    // more than one so these are probably dupes
                    if (qso.Status == QSOStatus.ValidQSO)
                    {
                        qso.HasBeenMatched = true;
                        qso.MatchingQSO = matchList[0];
                       // qso.QSOHasDupes = true;

                        matchList[0].HasBeenMatched = true;
                        matchList[0].MatchingQSO = qso;

                       // Console.WriteLine("Match - 1: " + matchList[0].ContactCall + " " + matchList[0].Band + " " + matchList[0].Mode + " " + matchList[0].QsoID);

                        //foreach (QSO dupe in matchList.Skip(1))
                        //{
                        //    count++;
                        //    Console.WriteLine("Dupe - 1: " + dupe.ContactCall + " " + dupe.Band + " " + dupe.Mode + " " + dupe.QsoID);
                        //    dupe.HasBeenMatched = true;
                        //    dupe.MatchingQSO = qso;
                        //    dupe.FirstMatchingQSO = matchList[0];
                        //    dupe.IsDuplicateMatch = true;
                        //}
                    }

                   // Console.WriteLine("Number of dupes-1: " + count.ToString());

                    return matchList;
            }
        }

        /// <summary>
        /// Remove the band component. Sometimes one of them changes band
        /// but the band is recorded wrong. Especially if not using rig control.
        /// </summary>
        /// <param name="qsos"></param>
        /// <param name="qso"></param>
        /// <returns></returns>
        internal List<QSO> SearchWithoutBand(IEnumerable<QSO> qsos, QSO qso)
        {
            List<QSO> matches;
            int queryLevel = 4;
            double qsoPoints;
            double matchQsoPoints;

            IEnumerable<QSO> enumerable;
            switch (ActiveContest)
            {
                case ContestName.CW_OPEN:
                    enumerable = cwOpenAnalyzer.RefineCWOpenMatch(qsos, qso, queryLevel);
                    break;
                default:
                    enumerable = hpqAnalyzer.RefineHQPMatch(qsos, qso, queryLevel);
                    break;
            }

            matches = enumerable.ToList();

            // band mismatch
            switch (matches.Count)
            {
                case 0:
                    switch (ActiveContest)
                    {
                        case ContestName.CW_OPEN:
                            // search without time now
                            matches = cwOpenAnalyzer.RefineCWOpenMatch(qsos, qso, 5).ToList();
                            break;
                        case ContestName.HQP:
                            matches = hpqAnalyzer.SearchWithoutModeHQP(qsos, qso);
                            break;
                    }

                    return matches;
                case 1:
                    qso.MatchingQSO = matches[0];
                    matches[0].MatchingQSO = qso;

                    qso.HasBeenMatched = true;
                    matches[0].HasBeenMatched = true;

                    // whos at fault? need to get qsos around contact for each guy
                    qsoPoints = DetermineBandFault(qso);
                    matchQsoPoints = DetermineBandFault(matches[0]);

                    if (qsoPoints.Equals(matchQsoPoints))
                    {
                        // can't tell who's at fault so let them both have point
                        return matches;
                    }

                    if (qsoPoints > matchQsoPoints)
                    {
                        matches[0].IsIncorrectBand = true;
                        matches[0].IncorrectValueMessage = $"{matches[0].Band} --> {qso.Band}";
                    }
                    else
                    {
                        qso.IsIncorrectBand = true;
                        qso.IncorrectValueMessage = $"{qso.Band} --> {matches[0].Band}";
                    }
                    return matches;
                default:
                    // duplicate incorrect QSOs
                    foreach (QSO matchQSO in matches)
                    {
                        if (qso.HasBeenMatched == false)
                        {
                            qso.MatchingQSO = matchQSO;
                            qso.HasBeenMatched = true;
                        }

                        if (matchQSO.HasBeenMatched == false)
                        {
                            // whos at fault? need to get qsos around contact for each guy
                            qsoPoints = DetermineBandFault(qso);
                            matchQsoPoints = DetermineBandFault(matchQSO);

                            if (qsoPoints.Equals(matchQsoPoints))
                            {
                                // can't tell who's at fault so let them both have point
                                return matches;
                            }

                            if (qsoPoints > matchQsoPoints)
                            {
                                matchQSO.IsIncorrectBand = true;
                                matchQSO.IncorrectValueMessage = $"{matchQSO.Band} --> {qso.Band}";
                            }
                            else
                            {
                                qso.IsIncorrectBand = true;
                                qso.IncorrectValueMessage = $"{qso.Band} --> {matchQSO.Band}";
                            }
                        }
                    }
                    return matches;
            }
        }

        #endregion

    } // end class
}
