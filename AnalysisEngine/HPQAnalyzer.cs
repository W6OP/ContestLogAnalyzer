using System;
using System.Collections.Generic;
using System.Linq;
using W6OP.CallParser;

namespace W6OP.ContestLogAnalyzer
{
    internal class HPQAnalyzer
    {
        internal LogAnalyzer logAnalyzer;

        readonly string[] States = { "AL", "AK", "AZ", "AR", "CA", "CO", "CT", "DE", "DC", "FL", "GA", "HI", "ID", "IL", "IN", "IA", "KS", "KY", "LA", "ME", "MD", "MA", "MI", "MN", "MS", "MO", "MT", "NE", "NV", "NH", "NJ", "NM", "NY", "NC", "ND", "OH", "OK", "OR", "PA", "RI", "SC", "SD", "TN", "TX", "UT", "VT", "VA", "WA", "WV", "WI", "WY", };
        readonly string[] Provinces = { "NL", "NS", "PE", "NB", "QC", "ON", "MB", "SK", "AB", "BC", "YT", "NT", "NU" };

        private const int TimeInterval = 10;

        internal HPQAnalyzer(LogAnalyzer logAnalyzerMain)
        {
            logAnalyzer = logAnalyzerMain;
        }

        /// <summary>
        /// Mark all QSOs that don't have the correct operator entity on one or more of their QSOs 
        /// entity set as invalid.
        /// This rarely finds that the operator made a mistake
        /// Finds where the entity is not consistent among all the QSOs made with that operator.
        /// </summary>
        /// <param name="qsoList"></param>
        /// <param name="entity"></param>
        internal void MarkIncorrectSentEntity(List<QSO> qsoList)
        {
            // if there is only one then check it is valid
            if (qsoList.Count == 1)
            {
                switch (qsoList[0].OperatorEntity)
                {
                    case "DX":
                        return;
                    case string _ when States.Contains(qsoList[0].OperatorEntity):
                        return;
                    case string _ when Provinces.Contains(qsoList[0].OperatorEntity):
                        return;
                    case string _ when Enum.IsDefined(typeof(HQPMults), qsoList[0].OperatorEntity):
                        return;
                    default:
                        qsoList[0].IsInvalidSentEntity = true;
                        return;
                }
            }

            // find the operator entity used on the majority of qsos
            var mostUsedOperatorEntity = qsoList
                .GroupBy(q => q.OperatorEntity)
                .OrderByDescending(gp => gp.Count())
                .Take(5)
                .Select(g => g.Key).ToList();

            List<QSO> qsos = qsoList.Where(q => q.OperatorEntity != mostUsedOperatorEntity[0] && q.Status == QSOStatus.ValidQSO).ToList();

            if (qsos.Any())
            {
                _ = qsos.Select(c => { c.IsInvalidSentEntity = true; return c; })
                        .ToList();
            }
        }

        /// <summary>
        /// Examines a single QSO (contact) and marks it as having an incorrect
        /// DX entity if the contact's logged entity appears inconsistent when
        /// compared with other QSOs using the same callsign.
        /// </summary>
        /// <param name="qso">
        /// The QSO record to validate. If null, the method returns immediately.
        /// </param>
        internal void MarkIncorrectContactEntities(QSO qso)
        {
            // ======== QUICK SAFETY CHECKS ========

            // If the passed-in QSO is null, there is nothing to validate.
            if (qso is null) return;

            // A grid was logged, not an entity, so there is nothing to mark wrong
            // (its entity was settled by SetEntityFromGrid() before the analysis).
            if (!string.IsNullOrEmpty(qso.ContactGrid))
            {
                return;
            }

            // ======== 1) WHAT THE OTHER STATION SENT, FROM ITS OWN LOG ========

            // If the other station sent a log and the same QSO is in it, its log says
            // what it sent: the logged entity is right if it matches, wrong if not.
            // This comes first because it is the only direct evidence; it handles a
            // station that sends different districts (several operators, or one that
            // moves) and two logs with the same call (WD6T and WD6T/KH6).
            QSO theirQSO = FindOtherSideForEntity(qso);

            if (theirQSO != null)
            {
                string sent = theirQSO.OperatorEntity;

                if (!string.IsNullOrEmpty(sent) && !string.Equals(sent, qso.ContactEntity, StringComparison.OrdinalIgnoreCase))
                {
                    qso.IncorrectDXEntityMessage = $"{qso.ContactEntity} --> {sent}";
                    qso.IsInvalidEntity = true;
                }

                return;
            }

            // ======== 2) NO LOG OR NO MATCHING QSO: MAJORITY VOTE ========

            // Look up all contest logs that contain the same contact callsign.
            // TryGetValue avoids a KeyNotFoundException and returns false if
            // the callsign is not present in the dictionary.
            if (!logAnalyzer.CallDictionary.TryGetValue(qso.ContactCall, out var tempLog)) return;

            // ======== GATHER MATCHING QSO LISTS ========

            // Collect all QSOs that share the same callsign, regardless of what
            // ContactEntity is recorded: each log's QSODictionary holds its QSOs by
            // contact call, so look the call up instead of searching every QSO.
            var matchingQSOsGeneral = new List<QSO>();
            foreach (ContestLog contestLog in tempLog)
            {
                if (contestLog.QSODictionary.TryGetValue(qso.ContactCall, out List<QSO> qsosForCall))
                {
                    matchingQSOsGeneral.AddRange(qsosForCall);
                }
            }

            // a call on the air as several stations at once (W1AW): only the QSOs
            // with the same one of its stations vote (W1AW/7 apart from W1AW/KH6)
            string group = LogAnalyzer.MultiStationGroup(qso.ContactCall, qso.ContactCallAsLogged);
            if (group.Length > 0)
            {
                matchingQSOsGeneral = matchingQSOsGeneral
                    .Where(q => LogAnalyzer.MultiStationGroup(q.ContactCall, q.ContactCallAsLogged) == group)
                    .ToList();
            }

            // If every QSO with this call has the same ContactEntity as the QSO
            // under inspection, they all agree. No further checks are needed.
            if (matchingQSOsGeneral.All(q => q.ContactEntity == qso.ContactEntity)) return;

            // ======== 2a) NEARBY VOTE ========

            // A call can be on the air from more than one place at once (W1AW/KH6 in
            // 2026 from LHN and MAU), so the QSOs that say most about this one are
            // those on the same band and mode within TimeInterval minutes: the other
            // stations working the same station at the same time. They decide when
            // they are clear: the QSO is wrong if at least two of them logged one
            // other entity and they outnumber those that logged this one (counting
            // this QSO), and right if any of them logged the same entity. Otherwise
            // (nothing nearby, or a single other QSO disagreeing) the whole contest
            // votes, as before.
            List<QSO> nearby = matchingQSOsGeneral
                .Where(q => q != qso && !q.IsInvalidEntity && q.Band == qso.Band && q.Mode == qso.Mode &&
                            Math.Abs(q.QSODateTime.Subtract(qso.QSODateTime).TotalMinutes) <= TimeInterval)
                .ToList();

            if (nearby.Count > 0)
            {
                int same = 1 + nearby.Count(q => string.Equals(q.ContactEntity, qso.ContactEntity, StringComparison.OrdinalIgnoreCase));

                var nearbyWinner = nearby
                    .Where(q => !string.Equals(q.ContactEntity, qso.ContactEntity, StringComparison.OrdinalIgnoreCase))
                    .GroupBy(q => q.ContactEntity, StringComparer.OrdinalIgnoreCase)
                    .OrderByDescending(g => g.Count())
                    .ThenBy(g => g.Key)
                    .FirstOrDefault();

                if (nearbyWinner != null && nearbyWinner.Count() >= 2 && nearbyWinner.Count() > same)
                {
                    qso.IncorrectDXEntityMessage = $"{qso.ContactEntity} --> {nearbyWinner.Key}";
                    qso.IsInvalidEntity = true;
                    return;
                }

                if (same > 1) return;
            }

            // ======== 2b) NEARBY NOT CLEAR: THE WHOLE CONTEST VOTES, SAME MODE FIRST ========

            // Only the QSOs in the same mode vote, when there are others in that mode
            // (2026-12-15): a call on the air from two places may use different modes
            // in each (W1AW/KH6 in 2026: all digital QSOs were with MAU, while phone
            // and CW, mostly LHN, outvoted it over the weekend). With no other QSO in
            // this mode, every mode votes, as before.
            List<QSO> voters = matchingQSOsGeneral.Where(q => q != qso && q.Mode == qso.Mode).Any()
                ? matchingQSOsGeneral.Where(q => q.Mode == qso.Mode).ToList()
                : matchingQSOsGeneral;

            // Group the voting QSOs (ignoring any marked invalid) by ContactEntity,
            // then order the groups by descending count so that the most common entity
            // appears first.  If there's a tie, sort alphabetically to keep the ordering stable.
            var winnerGroup = voters
                .Where(q => !q.IsInvalidEntity)
                .GroupBy(q => q.ContactEntity)
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Key)
                .FirstOrDefault();

            // Extract the leading ContactEntity name from the winning group.
            // May be null if no valid groups exist.
            string entity = winnerGroup?.Key;

            // If there is no clear winner (either no groups or only a single item
            // in the winning group), fall back to an external callsign lookup service
            // to try to infer the correct entity.
            if (winnerGroup == null || winnerGroup.Count() <= 1)
            {
                // Use the call lookup to retrieve potential country/province information.
                var hitList = CountryLookUp.Hits(logAnalyzer.CallLookUp, qso.ContactCall)?.ToList() ?? new List<Hit>();

                if (hitList.Count != 0)
                {
                    // Default to the country returned from the lookup.
                    entity = hitList[0].Country;

                    switch (entity)
                    {
                        case "United States of America":
                            // If the logged entity is longer than two characters
                            // (or is a known province), treat the province as the entity.
                            if (qso.ContactEntity.Length > 2 || Provinces.Contains(qso.ContactEntity))
                            {
                                entity = hitList[0].Province;
                            }
                            // If the logged entity is a known US state abbreviation, accept it.
                            else if (States.Contains(qso.ContactEntity))
                            {
                                return;
                            }
                            break;

                        case "Canada":
                            // Apply similar logic for Canadian provinces.
                            if (qso.ContactEntity.Length > 2 || Provinces.Contains(qso.ContactEntity))
                            {
                                entity = hitList[0].Admin1;
                            }
                            else
                            {
                                return; // The current entity is already a valid province.
                            }
                            break;

                        case "Hawaii":
                            // Hawaii is a special case—no changes needed.
                            return;

                        default:
                            // If this is an HQP (headquarters) contact, treat it as DX (foreign).
                            if (qso.IsHQPEntity) entity = "DX";
                            break;
                    }
                }
            }

            // ======== FLAG QSO IF ENTITY IS INCONSISTENT ========

            // If the best-guess entity name does not contain the currently recorded
            // entity (case-insensitive), mark the QSO as invalid and store a message
            // indicating the suggested correction.
            if (!string.IsNullOrEmpty(entity) &&
                entity.IndexOf(qso.ContactEntity, StringComparison.OrdinalIgnoreCase) < 0)
            {
                qso.IncorrectDXEntityMessage = $"{qso.ContactEntity} --> {entity}";
                qso.IsInvalidEntity = true;
            }
        }

        /// <summary>
        /// HQP: a Hawai'i station logged a grid for the contact (FT8 and other
        /// digital modes send one). The entity was worked out from it at load, from
        /// QRZ.com or the call sign prefix, so it is never marked incorrect. It is
        /// replaced by what the other station sent in its own log, which is direct
        /// evidence (a station operating away from home sends where it is, while
        /// QRZ.com gives where it is licensed). With no such log, a contact whose
        /// state or province wasn't found takes the one most other logs have for it.
        /// </summary>
        internal void SetEntityFromGrid(QSO qso)
        {
            string entity = null;
            QSO theirQSO = FindOtherSideForEntity(qso);

            if (theirQSO != null && IsEntity(theirQSO.OperatorEntity))
            {
                entity = theirQSO.OperatorEntity.ToUpper();
            }
            else if (qso.ContactLocationUnknown && logAnalyzer.CallDictionary.TryGetValue(qso.ContactCall, out List<ContestLog> logs))
            {
                entity = logs
                    .SelectMany(l => l.QSODictionary.TryGetValue(qso.ContactCall, out List<QSO> qsos) ? qsos : new List<QSO>())
                    .Where(q => q != qso && string.IsNullOrEmpty(q.ContactGrid) && !q.IsInvalidEntity
                        && (States.Contains(q.ContactEntity) || Provinces.Contains(q.ContactEntity)))
                    .GroupBy(q => q.ContactEntity)
                    .OrderByDescending(g => g.Count())
                    .ThenBy(g => g.Key)
                    .FirstOrDefault()?.Key;
            }

            if (entity == null || entity == qso.ContactEntity)
            {
                return;
            }

            switch (entity)
            {
                case string _ when States.Contains(entity):
                    qso.ContactCountry = "UNITED STATES OF AMERICA";
                    break;
                case string _ when Provinces.Contains(entity):
                    qso.ContactCountry = "CANADA";
                    break;
                case string _ when Enum.IsDefined(typeof(HQPMults), entity):
                    qso.ContactCountry = "HAWAII";
                    break;
                default:
                    // "DX": the country from the call sign prefix
                    Hit hit = CountryLookUp.Hits(logAnalyzer.CallLookUp, qso.ContactCall)?.FirstOrDefault();
                    if (hit == null)
                    {
                        return;
                    }
                    qso.ContactCountry = hit.Country;
                    break;
            }

            qso.ContactEntity = entity;
            qso.ContactLocationUnknown = false;
        }

        private bool IsEntity(string value)
        {
            return !string.IsNullOrEmpty(value)
                && (value.ToUpper() == "DX" || States.Contains(value.ToUpper()) || Provinces.Contains(value.ToUpper())
                    || Enum.IsDefined(typeof(HQPMults), value.ToUpper()));
        }

        /// <summary>
        /// The other side of this QSO in the contacted station's own log(s), for the
        /// entity check: a QSO with the two calls the other way round, on the same
        /// band and mode, within TimeInterval minutes; the nearest in time if there
        /// is more than one.
        ///
        /// The mode must match (2026-12-12). A QSO in another mode a few minutes
        /// away is usually a different QSO, and may be with a different station on
        /// the same call: in 2026 W1AW/KH6 was on the air from LHN, with no log,
        /// and from MAU, with a check log, and QSOs with the LHN station were
        /// rejected as "LHN --> MAU" against the MAU station's QSOs in other modes.
        /// </summary>
        /// <returns>The QSO, or null if the station sent no log or the QSO isn't in it.</returns>
        private QSO FindOtherSideForEntity(QSO qso)
        {
            QSO best = null;
            double bestMinutes = double.MaxValue;

            string group = LogAnalyzer.MultiStationGroup(qso.ContactCall, qso.ContactCallAsLogged);

            foreach (ContestLog contestLog in logAnalyzer.LogsOwnedBy(qso.ContactCall))
            {
                // W1AW/7 isn't the station that sent the W1AW/KH6 log
                if (group.Length > 0 && LogAnalyzer.MultiStationGroup(qso.ContactCall, contestLog.LogHeader?.CallSignAsSent) != group)
                {
                    continue;
                }

                if (!contestLog.QSODictionary.TryGetValue(qso.OperatorCall, out List<QSO> theirQSOs))
                {
                    continue;
                }

                foreach (QSO theirs in theirQSOs)
                {
                    if (theirs.Band != qso.Band || theirs.Mode != qso.Mode || theirs.ContactCall != qso.OperatorCall)
                    {
                        continue;
                    }

                    double minutes = Math.Abs(theirs.QSODateTime.Subtract(qso.QSODateTime).TotalMinutes);

                    if (minutes > TimeInterval)
                    {
                        continue;
                    }

                    // the nearer time wins
                    if (best == null || minutes < bestMinutes)
                    {
                        best = theirs;
                        bestMinutes = minutes;
                    }
                }
            }

            return best;
        }

        /// <summary>
        /// HQP only
        /// Is this a Hawai'in station then, state, province or DX are valid.
        /// Non Hawaiin station then
        /// if US or Canadian - Hawwai'in entity
        /// DX then Hawai'in entity
        /// </summary>
        /// <param name="qso"></param>
        /// <param name="contestLogList"></param>
        /// <returns></returns>
        internal void MarkIncorrectContactEntitiesOriginal(QSO qso)
        {
            int matchCount = 0;
            List<QSO> matchingQSOSpecific = null;
            List<QSO> matchingQSOsGeneral = null;
            string entity = null;

            // using a CallDictionary speeds up from 28 sec to 12 sec
            List<ContestLog> tempLog = logAnalyzer.CallDictionary[qso.ContactCall];

            // get a list of all QSOs with the same contact callsign and same entity
            matchingQSOSpecific = tempLog.SelectMany(z => z.QSOCollection).Where(q => q.ContactCall == qso.ContactCall && q.ContactEntity == qso.ContactEntity).ToList();

            // get a list of all QSOs with the same contact callsign but may have different entity
            matchingQSOsGeneral = tempLog.SelectMany(z => z.QSOCollection).Where(q => q.ContactCall == qso.ContactCall).ToList();

            // if the above counts are different then someone is wrong
            matchCount = matchingQSOsGeneral.Count - matchingQSOSpecific.Count;

            // if no mismatches then assume it is correct
            if (matchCount == 0)
            {
                return;
            }

            // need to have more than two QSOs to VOTE on most prevalent contactEntity

            // https://stackoverflow.com/questions/17323804/compare-two-lists-via-one-property-using-linq
            // if matchingQSOSpecific and matchingQSOsGeneral are not equal this will give a list with the majority of values (inner join)
            // actually it gives a list of the majority of values that match - so could return only one item
            IEnumerable<QSO> majorityContactEntities = from firstQSO in matchingQSOSpecific
                                                       join secondQSO in matchingQSOsGeneral
                                                       on firstQSO.ContactEntity equals secondQSO.ContactEntity
                                                       into matches
                                                       where matches.Any()
                                                       select firstQSO;

            if (majorityContactEntities.Count() > 1)
            {
                QSO firstMatch = majorityContactEntities.FirstOrDefault();
                entity = firstMatch.ContactEntity;
            }
            else // count = 1 so use the items in the larger list
            {
                // these must be Lists, not IEnumerable so .Except works - only look at QSOs with valid entities
                List<QSO> listWithMostEntries = (new List<List<QSO>> { matchingQSOSpecific, matchingQSOsGeneral })
                   .OrderByDescending(x => x.Count())
                   .Take(1).FirstOrDefault().Where(q => q.IsInvalidEntity == false).ToList();

                List<QSO> listWithLeastEntries = (new List<List<QSO>> { matchingQSOSpecific, matchingQSOsGeneral })
                   .OrderBy(x => x.Count())
                   .Take(1).FirstOrDefault().Where(q => q.IsInvalidEntity == false).ToList();

                // we have enough to vote
                if (listWithMostEntries.Count() > 2)
                {
                    // we want to take the list with the most entries and remove the entries in the least entries list
                    QSO firstMatch = listWithMostEntries.Except(listWithLeastEntries).FirstOrDefault();
                    entity = firstMatch.ContactEntity;
                }
                else
                { // two entries, either could be correct
                    IEnumerable<Hit> hitCollection = CountryLookUp.Hits(logAnalyzer.CallLookUp, qso.ContactCall);
                    List<Hit> hitList = hitCollection.ToList();
                    if (hitList.Count != 0)
                    {
                        entity = hitList[0].Country;

                        switch (entity)
                        {
                            case "United States of America":
                                if (qso.ContactEntity.Length > 2)
                                {
                                    entity = hitList[0].Province;
                                }
                                else if (Provinces.Contains(qso.ContactEntity))
                                {
                                    entity = hitList[0].Province;
                                }
                                else
                                {
                                    if (States.Contains(qso.ContactEntity))
                                    {
                                        return;
                                    }
                                }
                                break;
                            case "Canada":
                                if (qso.ContactEntity.Length > 2)
                                {
                                    entity = hitList[0].Admin1;
                                }
                                else
                                {
                                    if (Provinces.Contains(qso.ContactEntity))
                                    {
                                        return;
                                    }
                                }
                                break;
                            case "Hawaii":
                                return;
                            default:
                                if (qso.IsHQPEntity)
                                {
                                    entity = "DX";
                                }
                                break;
                        }
                    }
                }
            }

            // if entity is different
            if (!entity.Contains(qso.ContactEntity))
            {
                qso.IncorrectDXEntityMessage = $"{qso.ContactEntity} --> {entity}";
                qso.IsInvalidEntity = true;
            }
        }

        /// <summary>
        /// Find duplicate QSOs.
        /// Do a Select for call, mode and band.
        /// The same call in a different Hawai'i district is a new QSO, not a dupe: a
        /// station that moves to another district (or sends a second one from a
        /// district line) can be worked again there (HQP manager, 2026-12-08).
        /// Other entities are not compared, so a mainland QSO logged again with a
        /// corrected state stays a dupe.
        /// </summary>
        /// <param name="qsoList"></param>
        internal void MarkDuplicates(List<QSO> qsoList)
        {
            List<QSO> matchList;
            //int count = 0;

            MarkCorrectedQSOs(qsoList);

            //Console.WriteLine("Dupe list:" + qsoList[0].OperatorCall);
            foreach (QSO qso in qsoList)
            {
                matchList = qsoList
                      .Where(y =>
                      y.Status == QSOStatus.ValidQSO &&
                      y.Band == qso.Band &&
                      y.Mode == qso.Mode &&
                      y.ContactCall == qso.ContactCall &&
                      !InDifferentDistricts(y, qso)).ToList();

                if (matchList.Count > 1)
                {
                    if (qso.Status == QSOStatus.ValidQSO)
                    {
                        // qso is the first of the dupes (the later ones are no longer
                        // valid). It is not marked as matched: it must still be checked
                        // against the other station's log, or a QSO that isn't in that
                        // log counts (K5QQ with WH6EY in 2026).
                        qso.QSOHasDupes = true;

                       // Console.WriteLine("Match: " + matchList[0].ContactCall + " " + matchList[0].Band + " " + matchList[0].Mode + " " + matchList[0].QsoID);

                        foreach (QSO dupe in matchList.Skip(1))
                        {
                            //count++;
                            //Console.WriteLine("Dupe: " + dupe.ContactCall + " " + dupe.Band + " " + dupe.Mode + " " + dupe.QsoID);
                            dupe.HasBeenMatched = true;
                            dupe.MatchingQSO = qso;
                            dupe.FirstMatchingQSO = matchList[0];
                            dupe.IsDuplicateMatch = true;
                        }
                    }
                }
            }
            //Console.WriteLine("Number of dupes: " + count.ToString());
            //var a = 1;
        }

        /// <summary>
        /// The longest gap, in minutes, between a QSO and the station logging the
        /// same contact again as a correction.
        /// </summary>
        private const int CorrectionMinutes = 3;

        /// <summary>
        /// A station that logs the same call again on the same band and mode within
        /// CorrectionMinutes, with a different location or form of the call, has
        /// corrected its first entry (KH6TU in 2026: K9DX IL at 1948, then K9DX/3
        /// DE at 1949). The later QSO is the one scored, and the earlier one is its
        /// dupe (2026-12-15). Run before the other dupes are marked, so the later
        /// QSO also keeps the set when the call is worked again hours later. A
        /// different Hawai'i district is a new QSO, not a correction (see
        /// MarkDuplicates).
        /// </summary>
        /// <param name="qsoList">The QSOs of one log.</param>
        private void MarkCorrectedQSOs(List<QSO> qsoList)
        {
            List<QSO> ordered = qsoList
                .Where(q => q.Status == QSOStatus.ValidQSO)
                .OrderBy(q => q.QSODateTime)
                .ToList();

            for (int i = 0; i < ordered.Count; i++)
            {
                QSO earlier = ordered[i];

                QSO later = ordered
                    .Skip(i + 1)
                    .TakeWhile(q => (q.QSODateTime - earlier.QSODateTime).TotalMinutes <= CorrectionMinutes)
                    .FirstOrDefault(q =>
                        q.Band == earlier.Band &&
                        q.Mode == earlier.Mode &&
                        q.ContactCall == earlier.ContactCall &&
                        !InDifferentDistricts(q, earlier) &&
                        (q.ContactEntity != earlier.ContactEntity ||
                         !string.Equals(q.ContactCallAsLogged ?? q.ContactCall, earlier.ContactCallAsLogged ?? earlier.ContactCall, StringComparison.OrdinalIgnoreCase)));

                if (later == null)
                {
                    continue;
                }

                later.QSOHasDupes = true;
                earlier.HasBeenMatched = true;
                earlier.MatchingQSO = later;
                earlier.FirstMatchingQSO = later;
                earlier.IsDuplicateMatch = true;
            }
        }

        /// <summary>
        /// A set of dupes is scored with its first QSO that passes every check
        /// (2026-12-13). MarkDuplicates keeps the first QSO of a set and rejects the
        /// rest as dupes before the other checks run. If the kept QSO is then
        /// rejected for another reason (not in the other station's log, a busted
        /// call, a wrong entity), the next dupe in log order is made valid and
        /// checked the same way, and so on until one passes. A dupe that fails is
        /// rejected for its own reason; the ones after the QSO that passes stay
        /// dupes of it.
        /// </summary>
        /// <param name="qsoList">The QSOs of one log.</param>
        /// <param name="check">The checks to run on a dupe made valid.</param>
        internal void PromoteDuplicates(List<QSO> qsoList, Action<QSO> check)
        {
            // the dupes of each kept QSO, in log order
            List<IGrouping<QSO, QSO>> sets = qsoList
                .Where(q => q.IsDuplicateMatch && q.FirstMatchingQSO != null)
                .GroupBy(q => q.FirstMatchingQSO)
                .ToList();

            foreach (IGrouping<QSO, QSO> set in sets)
            {
                QSO kept = set.Key;

                if (kept.Status != QSOStatus.InvalidQSO)
                {
                    continue;
                }

                List<QSO> dupes = set.ToList();

                for (int i = 0; i < dupes.Count; i++)
                {
                    QSO candidate = dupes[i];

                    // un-reject it (the setter only clears a dupe) and forget the
                    // dupe's links, so it is checked like any other QSO
                    candidate.IsDuplicateMatch = false;
                    candidate.HasBeenMatched = false;
                    candidate.MatchingQSO = null;
                    candidate.FirstMatchingQSO = null;

                    check(candidate);

                    if (candidate.Status == QSOStatus.InvalidQSO)
                    {
                        continue;
                    }

                    // this one counts: the rest are its dupes
                    kept.QSOHasDupes = false;
                    candidate.QSOHasDupes = i < dupes.Count - 1;

                    foreach (QSO dupe in dupes.Skip(i + 1))
                    {
                        dupe.MatchingQSO = candidate;
                        dupe.FirstMatchingQSO = candidate;
                    }

                    break;
                }
            }
        }

        /// <summary>
        /// True when both QSOs logged the contacted station in a Hawai'i district,
        /// and not the same one.
        /// </summary>
        private static bool InDifferentDistricts(QSO a, QSO b)
        {
            return Enum.IsDefined(typeof(HQPMults), a.ContactEntity ?? "") &&
                   Enum.IsDefined(typeof(HQPMults), b.ContactEntity ?? "") &&
                   !string.Equals(a.ContactEntity, b.ContactEntity, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Need to look through every log and find the match for this QSO.
        /// If there are no matches either the call is busted or it is a unique
        /// call. If the QSO has a time match but the calls don't match we need
        /// to do some work to see if the call is busted.
        /// 
        /// Get a list of all logs from the CallDictionary that have this call sign in it
        /// Now we can query the QSODictionary for each QSO that may match
        /// 
        /// We can also flag some duplicates here
        /// </summary>
        /// <param name="contestLog"></param>
        /// <param name="qso"></param>
        internal void FindHQPMatchingQsos(QSO qso)
        {
            IEnumerable<ContestLog> contestLogs;

            // all logs with this operator call sign
            if (logAnalyzer.CallDictionary.ContainsKey(qso.OperatorCall))
            {
                contestLogs = logAnalyzer.CallDictionary[qso.OperatorCall];

                // if there is only one log this call is in, and the station sent no
                // log of its own, then it is unique. A station that sent a log is
                // checked against it (until 2026-12-14 JF1TEU, in no other log, was
                // unique although it sent one)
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
            }
            else if (logAnalyzer.LogsOwnedBy(qso.ContactCall).Count > 0)
            {
                // no log has a QSO with me, but the station I logged sent one: it
                // is searched (and the QSO is not in it)
                contestLogs = logAnalyzer.LogsOwnedBy(qso.ContactCall);
            }
            else
            {
                // i.e. JF2IWL made 3 qsos and those three got in the CallDictionary
                // pointing at JF2IWL. However none of the 3 sent in a log so JF2IWL
                // does not appear in the CallDictionary as there are no logs that
                // have a QSO for him so consider his valid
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
            if (logAnalyzer.LogsOwnedBy(qso.ContactCall).Count == 0)
            {
                qso.NoMatchingLog = true;
                qso.HasBeenMatched = true;
                return;
            }

            // no reason to process if it already has a match
            if (qso.HasBeenMatched)
            {
                return;
            }

            // List of List<QSO> from the list of contest logs that match this operator call sign
            SelectQSOs(contestLogs, qso);
        }

        /// <summary>
        /// We have a list of all logs from the CallDictionary that have this call sign in it.
        /// Now we can query the QSODictionary for each QSO that may match.
        /// We can also flag some duplicates here.
        /// </summary>
        /// <param name="contestLogs"></param>
        /// <param name="qso"></param>
        private void SelectQSOs(IEnumerable<ContestLog> contestLogs, QSO qso)
        {
            IEnumerable<QSO> enumerable;
            List<QSO> matches;

            // the QSOs that could be the other side of this one, found once by looking
            // the call up in each log; every search level below filters this list
            List<QSO> qsosFlattened = logAnalyzer.FindOtherSideQSOs(contestLogs, qso);

            // Start the search process
            enumerable = logAnalyzer.FullParameterSearch(qsosFlattened, qso);

#if DEBUG
            if (qso.ParentLog.LogOwner == "AH6KO")
            {
                var invalidQsos = qso.ParentLog.QSOCollection.Where(q => q.Status == QSOStatus.InvalidQSO).ToList();
            }
#endif

            // if the qso has been matched at any previous level we don't need to continue
            if (qso.HasBeenMatched)
            {
                return;
            }

            matches = enumerable.ToList();

            // ok, no hits yet so lets do some more checking and see if we find something with a different call
            switch (matches.Count) // && qso.ContactCall == "AH6SZ"
            {
                case 0:
                    logAnalyzer.LastChanceMatch(qso);

                    // a call on the bad call list is busted even though the other
                    // station's log may be a check log that doesn't hold this QSO (a
                    // call signed in a way the station never used was already busted
                    // by MarkCallDesignatorNotUsed, before the entity check)
                    if (!qso.HasBeenMatched && logAnalyzer.CheckBadCallList(qso))
                    {
                        qso.HasBeenMatched = true;
                        return;
                    }

                    // nothing in the other station's log matches this QSO, not even one with a
                    // busted call, so it is not in that log and is rejected (rule confirmed 2026-12-09).
                    // A check log may cover only part of the station's operating (W1AW/KH6 in 2026
                    // sent one operator's QSOs as a check log), so a QSO missing from one still counts.
                    // A log with no QSO at all in this QSO's mode doesn't cover that mode
                    // (2026: K5CM, WD0BRP, N5KW, VE3RQ, F4BHK and K0TC sent no digital QSOs,
                    // though KH6HAM and WH6EY logged them on FT8): the QSO is judged as if
                    // the station sent no log, and counts (user's choice, 2026-12-15, also
                    // put to the HQP manager).
                    if (!qso.HasBeenMatched && !logAnalyzer.LogsOwnedBy(qso.ContactCall).Any(log => log.QSOCollection.Any(q => q.Mode == qso.Mode)))
                    {
                        qso.NoMatchingLog = true;
                        qso.HasBeenMatched = true;
                        return;
                    }

                    if (!qso.HasBeenMatched && logAnalyzer.LogsOwnedBy(qso.ContactCall).All(log => !log.IsCheckLog))
                    {
                        qso.IsNotInLog = true;
                        qso.HasBeenMatched = true;
                    }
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
                    Console.WriteLine("FindHQPMatchingQsos: 7 " + matches.Count.ToString());
                    break;
            }
        }

        /// <summary>
        /// Check to see if the Entity is incorrect.
        /// </summary>
        /// <param name="qsos"></param>
        /// <param name="qso"></param>
        /// <returns></returns>
        internal List<QSO> SearchWithoutEntity(IEnumerable<QSO> qsos, QSO qso, bool isOperator)
        {
            IEnumerable<QSO> enumerable;
            List<QSO> matches;
            int queryLevel = 2;

            if (isOperator)
            {
                queryLevel = 3;
            }

            enumerable = RefineHQPMatch(qsos, qso, queryLevel);
            matches = enumerable.ToList();

            // this is hit only if previous switch hit case 0: so we up the time interval
            switch (matches.Count)
            {
                case 0:
                    if (isOperator)
                    {
                        matches = logAnalyzer.SearchWithoutBand(qsos, qso);
                    }
                    else
                    {
                        matches = SearchWithoutEntity(qsos, qso, true);
                    }
                    return matches;
                case 1:
                    qso.HasBeenMatched = true;
                    qso.MatchingQSO = matches[0];

                    if (matches[0].Status == QSOStatus.ValidQSO)
                    {
                        matches[0].MatchingQSO = qso;
                        matches[0].HasBeenMatched = true;
                        if (isOperator)
                        {
                            matches[0].IncorrectDXEntityMessage = $"{matches[0].OperatorEntity} --> {qso.ContactEntity}";
                        }
                        else
                        {
                            matches[0].IncorrectDXEntityMessage = $"{matches[0].ContactEntity} --> {qso.OperatorEntity}";
                        }
                        matches[0].IsInvalidEntity = true;
                    }
                    return matches;
                case 2:
                    qso.HasBeenMatched = true;
                    qso.MatchingQSO = matches[0];

                    if (matches[0].Status == QSOStatus.ValidQSO)
                    {
                        matches[0].MatchingQSO = qso;
                        matches[0].HasBeenMatched = true;
                        if (isOperator)
                        {
                            matches[0].IncorrectDXEntityMessage = $"{matches[0].OperatorEntity} --> {qso.ContactEntity}";
                        }
                        else
                        {
                            matches[0].IncorrectDXEntityMessage = $"{matches[0].ContactEntity} --> {qso.OperatorEntity}";
                        }
                        matches[0].IsInvalidEntity = true;
                    }

                    if (matches[1].Status == QSOStatus.ValidQSO)
                    {
                        matches[1].MatchingQSO = qso;
                        matches[1].HasBeenMatched = true;
                        if (isOperator)
                        {
                            matches[1].IncorrectDXEntityMessage = $"{matches[1].OperatorEntity} --> {qso.ContactEntity}";
                        }
                        else
                        {
                            matches[1].IncorrectDXEntityMessage = $"{matches[1].ContactEntity} --> {qso.OperatorEntity}";
                        }
                        matches[1].IsInvalidEntity = true;
                    }
                    return matches;
                default:
                    Console.WriteLine("FindHQPMatches: 2");
                    return matches;
            }
        }

        /// <summary>
        /// Search without useing the mode.
        /// </summary>
        /// <param name="qsos"></param>
        /// <param name="qso"></param>
        /// <returns></returns>
        internal List<QSO> SearchWithoutModeHQP(IEnumerable<QSO> qsos, QSO qso)
        {
            IEnumerable<QSO> enumerable;
            List<QSO> matches;
            int queryLevel = 5;
            double qsoPoints;
            double matchQsoPoints;

            enumerable = RefineHQPMatch(qsos, qso, queryLevel);

            // don't ToList() unless something returned
            matches = enumerable.ToList();

            // this is hit only if previous switch hit case 0: so we up the time interval
            switch (matches.Count)
            {
                case 0:
                    return matches;
                case 1:
                    qso.MatchingQSO = matches[0];
                    matches[0].MatchingQSO = qso;

                    qso.HasBeenMatched = true;
                    matches[0].HasBeenMatched = true;

                    // a mode that doesn't fit its own logged frequency loses first
                    if (RejectModeByBandPlan(qso, matches[0]))
                    {
                        return matches;
                    }

                    // whos at fault? need to get qsos around contact for each guy
                    qsoPoints = DetermineModeFault(qso);
                    matchQsoPoints = DetermineModeFault(matches[0]);

                    if (qsoPoints.Equals(matchQsoPoints))
                    {
                        // can't tell who's at fault so let them both have point
                        return matches;
                    }

                    if (qsoPoints > matchQsoPoints)
                    {
                        matches[0].IsIncorrectMode = true;
                        matches[0].IncorrectValueMessage = $"{matches[0].Mode} --> {qso.Mode}";
                    }
                    else
                    {
                        qso.IsIncorrectMode = true;
                        qso.IncorrectValueMessage = $"{qso.Mode} --> {matches[0].Mode}";
                    }
                    return matches;
                default:
                    // duplicate incorrect mode QSOs
                    foreach (QSO matchQSO in matches)
                    {
                        if (matchQSO.HasBeenMatched == false)
                        {
                            // should this be a collection?
                            qso.MatchingQSO = matchQSO;
                            qso.HasBeenMatched = true;

                            matchQSO.MatchingQSO = qso;
                            matchQSO.HasBeenMatched = true;

                            // a mode that doesn't fit its own logged frequency loses first
                            if (RejectModeByBandPlan(qso, matchQSO))
                            {
                                continue;
                            }

                            // whos at fault? need to get qsos around contact for each guy
                            qsoPoints = DetermineModeFault(qso);
                            matchQsoPoints = DetermineModeFault(matchQSO);

                            if (qsoPoints.Equals(matchQsoPoints))
                            {
                                // can't tell who's at fault so let them both have point
                                return matches;
                            }

                            if (qsoPoints > matchQsoPoints)
                            {
                                matchQSO.IsIncorrectMode = true;
                                matchQSO.IncorrectValueMessage = $"{matchQSO.Mode} --> {qso.Mode}";

                            }
                            else
                            {
                                qso.IsIncorrectMode = true;
                                qso.IncorrectValueMessage = $"{qso.Mode} --> {matchQSO.Mode}";
                            }
                        }
                    }
                    return matches;
            }
        }

        /// <summary>
        /// // this can have more entries than qsos because the list is flattened
        /// </summary>
        /// <param name="contestLogs"></param>
        /// <param name="qso"></param>
        /// <returns></returns>
        internal IEnumerable<QSO> RefineHQPMatch(IEnumerable<QSO> qsos, QSO qso, int queryLevel)
        {
            IEnumerable<QSO> matches;

            switch (queryLevel)
            {
                case 1:
                    // full search - QSO: 14038 CW 2020-08-22 0430 KH6EU 599 KON KH6TU 599 MAU
                    //               QSO: 14038 CW 2020-08-22 0430 KH6TU 599 MAU KH6EU 599 KON 
                    matches = qsos
                    .Where(y => y.Band == qso.Band
                                && y.Mode == qso.Mode
                                && y.ContactEntity == qso.OperatorEntity
                                && y.OperatorEntity == qso.ContactEntity
                                && Math.Abs(y.QSODateTime.Subtract(qso.QSODateTime).TotalMinutes) <= TimeInterval);
                    return matches;
                case 2:
                    // without y.ContactEntity == qso.OperatorEntity - 
                    // QSO: 14034 CW 2020-08-22 1732 KH6TU 599 MAU W7JMM 599 OR  
                    // QSO: 21000 CW 2020-08-22 1732 W7JMM 599 OR WH6TU 599 MAU
                    matches = qsos
                    .Where(y => y.Band == qso.Band
                                && y.Mode == qso.Mode
                                && y.OperatorEntity == qso.ContactEntity
                                && Math.Abs(y.QSODateTime.Subtract(qso.QSODateTime).TotalMinutes) <= TimeInterval);
                    return matches;
                case 3:
                    // without y.OperatorCall == qso.ContactCall -
                    //  QSO: 14034 CW 2020-08-22 1732 KH6TU 599 MAU W7JMM 599 OR  
                    //  QSO: 21000 CW 2020-08-22 1732 W7JMM 599 OR WH6TU 599 MAU
                    matches = qsos
                    .Where(y => y.Band == qso.Band
                                && y.Mode == qso.Mode
                                && y.ContactEntity == qso.OperatorEntity
                                && Math.Abs(y.QSODateTime.Subtract(qso.QSODateTime).TotalMinutes) <= TimeInterval);
                    return matches;
                case 4:
                    // without y.Band == qso.Band -
                    //  QSO: 14034 CW 2020-08-22 1732 KH6TU 599 MAU W7JMM 599 OR  
                    //  QSO: 21000 CW 2020-08-22 1732 W7JMM 599 OR WH6TU 599 MAU
                    matches = qsos
                    .Where(y => y.Mode == qso.Mode
                                && y.ContactEntity == qso.OperatorEntity
                                && y.OperatorEntity == qso.ContactEntity
                                && Math.Abs(y.QSODateTime.Subtract(qso.QSODateTime).TotalMinutes) <= TimeInterval);
                    return matches;
                case 5:
                    // general search
                    matches = qsos
                    .Where(y => y.Band == qso.Band
                                && y.ContactEntity == qso.OperatorEntity
                                && y.OperatorEntity == qso.ContactEntity
                                && Math.Abs(y.QSODateTime.Subtract(qso.QSODateTime).TotalMinutes) <= TimeInterval);
                    return matches;
                case 6:
                    // this is a full search only with mismatching contact and operator calls
                    matches = qsos
                   .Where(y => y.Band == qso.Band
                               && y.Mode == qso.Mode
                               && y.ContactEntity == qso.OperatorEntity
                               && y.OperatorEntity == qso.ContactEntity
                               && Math.Abs(y.QSODateTime.Subtract(qso.QSODateTime).TotalMinutes) <= TimeInterval);

                    switch (matches.ToList().Count)
                    {
                        case 0:
                            matches = RefineHQPMatch(qsos, qso, 7);
                            break;
                        case 1:
                            return matches;
                        default:
                            matches = RefineHQPMatch(qsos, qso, 8);
                            break;
                    }

                    return matches;
                case 7:
                    // this is a full search only with mismatching contact and operator calls
                    matches = qsos
                   .Where(y => y.Band == qso.Band
                               && y.Mode == qso.Mode
                               && (y.ContactEntity == qso.OperatorEntity
                               || y.OperatorEntity == qso.ContactEntity)
                               && Math.Abs(y.QSODateTime.Subtract(qso.QSODateTime).TotalMinutes) <= TimeInterval);
                    return matches;
                case 8:
                    // this is a full search only with mismatching entities
                    matches = qsos
                   .Where(y => y.Band == qso.Band
                               && y.Mode == qso.Mode
                               && Math.Abs(y.QSODateTime.Subtract(qso.QSODateTime).TotalMinutes) <= TimeInterval);
                    return matches;
                default:
                    Console.WriteLine("Failed search: " + qso.RawQSO);
                    return new List<QSO>();
            }
        }

        /// <summary>
        /// Two sides of a QSO logged different modes. If exactly one side's mode
        /// contradicts the frequency it logged (CW at 21270, in the phone segment,
        /// or phone at 14030), that side is rejected and true is returned. Otherwise
        /// nothing is decided here and the fault scoring is used.
        /// </summary>
        private bool RejectModeByBandPlan(QSO qso, QSO matchQSO)
        {
            bool? qsoFits = ModeFitsFrequency(qso);
            bool? matchFits = ModeFitsFrequency(matchQSO);

            if (qsoFits == false && matchFits == true)
            {
                qso.IsIncorrectMode = true;
                qso.IncorrectValueMessage = $"{qso.Mode} --> {matchQSO.Mode}";
                return true;
            }

            if (matchFits == false && qsoFits == true)
            {
                matchQSO.IsIncorrectMode = true;
                matchQSO.IncorrectValueMessage = $"{matchQSO.Mode} --> {qso.Mode}";
                return true;
            }

            return false;
        }

        /// <summary>
        /// Whether a QSO's mode fits the band plan at its logged frequency: false
        /// for CW or digital above the CW and data segment (the start of the US
        /// phone segment), or phone below the lowest phone use in any region.
        /// Null when it can't be told: 160 m, a band-edge frequency that only names
        /// the band (no rig control), or a frequency that isn't a number.
        /// </summary>
        internal bool? ModeFitsFrequency(QSO qso)
        {
            if (!logAnalyzer.UsesRigControl(qso.Frequency) ||
                !double.TryParse(qso.Frequency, System.Globalization.NumberStyles.Float,
                                 System.Globalization.CultureInfo.InvariantCulture, out double kHz))
            {
                return null;
            }

            // band edges, the lowest phone use worldwide, the start of the US phone segment
            (double low, double high, double phoneFloor, double cwCeiling)[] plan =
            {
                (3500, 4000, 3600, 3600),
                (7000, 7300, 7040, 7125),
                (14000, 14350, 14100, 14150),
                (21000, 21450, 21150, 21200),
                (28000, 29700, 28300, 28300),
            };

            foreach (var band in plan)
            {
                if (kHz >= band.low && kHz <= band.high)
                {
                    if (qso.Mode == QSOMode.PH)
                    {
                        return kHz >= band.phoneFloor;
                    }

                    return kHz <= band.cwCeiling;
                }
            }

            return null;
        }

        /// <summary>
        /// Determine which operator has the mode incorrect.
        /// </summary>
        /// <param name="qso">QSO</param>
        /// <returns>double</returns>
        private double DetermineModeFault(QSO qso)
        {
            ContestLog contestLog = qso.ParentLog;
            string frequency = qso.Frequency;
            double qsoPoints = 0;

            // bonus point for having rig control frequency
            if (logAnalyzer.UsesRigControl(frequency))
            {
                qsoPoints += 1;
                // if the log shows he was only on one band & rig control he wins
                if (contestLog.IsSingleMode)
                {
                    return 99.0;
                }
            }
            else
            {
                qsoPoints -= 1;
            }

            qsoPoints += InspectPreviousQSOsForMode(qso, contestLog, frequency);

            qsoPoints += InspectNextQSOsForMode(qso, contestLog, frequency);

            return qsoPoints;
        }

        /// <summary>
        /// Check the 10 previous QSOs
        /// </summary>
        /// <param name="qso">QSO</param>
        /// <param name="contestLog">ContestLog</param>
        /// <param name="frequency">string</param>
        /// <returns>double</returns>
        private double InspectPreviousQSOsForMode(QSO qso, ContestLog contestLog, string frequency)
        {
            double qsoPoints = 0;

            foreach (QSO previousQSO in LogAnalyzer.StepsBack(qso, contestLog.QSOCollection))
            {
                if (previousQSO != null)
                {
                    if (previousQSO.IsIncorrectMode == true)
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

                    if (previousQSO.Mode == qso.Mode)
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
        private double InspectNextQSOsForMode(QSO qso, ContestLog contestLog, string frequency)
        {
            double qsoPoints = 0;

            foreach (QSO nextQSO in LogAnalyzer.StepsForward(qso, contestLog.QSOCollection))
            {
                if (nextQSO != null)
                {
                    // the mode flag, as looking back does (until 3.0.10 this read the band flag)
                    if (nextQSO.IsIncorrectMode == true)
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

                    if (nextQSO.Mode == qso.Mode)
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
                    // extra half point because he just ended and more likely to be correct
                    qsoPoints += 1.5;
                }
            }

            return qsoPoints;
        }



    } // end class
}
