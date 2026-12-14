using System;
using System.Collections.Generic;
using System.Linq;
using W6OP.CallParser;

namespace W6OP.ContestLogAnalyzer
{
    /// <summary>
    /// The country (DXCC entity) of a call (the contest manager's rule,
    /// 2026-12-14): look in the CallParser first. If its hits are for more than
    /// one DXCC entity, ask QRZ.com and use the hit for the entity QRZ.com gives.
    /// If QRZ.com has no entry (or isn't logged on, or fails, or gives an entity
    /// none of the hits has), use the first hit the CallParser returned.
    ///
    /// Hits for the same entity (a country and one of its provinces) agree on
    /// the entity, so they don't need QRZ.com.
    /// </summary>
    internal static class CountryLookUp
    {
        /// <summary>
        /// The hit to use for the call, or null when the CallParser has none.
        /// </summary>
        internal static Hit BestHit(CallLookUp callLookUp, string callSign)
        {
            List<Hit> hits = Hits(callLookUp, callSign);
            return hits.Count == 0 ? null : hits[0];
        }

        /// <summary>
        /// The CallParser's hits for the call, with the hit chosen by the rule
        /// first, so code that reads the first hit gets it.
        /// </summary>
        internal static List<Hit> Hits(CallLookUp callLookUp, string callSign)
        {
            List<Hit> hits = callLookUp.LookUpCall(callSign)?.ToList() ?? new List<Hit>();

            if (hits.Select(hit => hit.DXCC).Distinct().Count() < 2)
            {
                return hits;
            }

            int dxcc = QrzDxcc(callLookUp, callSign);
            Hit chosen = dxcc == 0 ? null : hits.FirstOrDefault(hit => hit.DXCC == dxcc);

            if (chosen == null || chosen == hits[0])
            {
                return hits;
            }

            List<Hit> reordered = new List<Hit>(hits.Count) { chosen };
            reordered.AddRange(hits.Where(hit => hit != chosen));
            return reordered;
        }

        /// <summary>
        /// The DXCC entity number QRZ.com has for the call, or 0 when it has no
        /// entry, isn't logged on or the lookup fails. QRZ.com keeps its answers,
        /// so a call is asked only once.
        /// </summary>
        private static int QrzDxcc(CallLookUp callLookUp, string callSign)
        {
            if (callLookUp.Qrz == null || !callLookUp.Qrz.IsLoggedOn)
            {
                return 0;
            }

            try
            {
                return callLookUp.LookUpQrz(callSign)?.Dxcc ?? 0;
            }
            catch (QrzException)
            {
                return 0;
            }
        }
    }
}
