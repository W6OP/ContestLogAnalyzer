using System.Collections.Generic;
using System.Diagnostics;
using System.Dynamic;

namespace W6OP.ContestLogAnalyzer
{
    public class ContestLog
    {
        /// <summary>
        /// 
        /// </summary>
        public ContestLog()
        {
            HQPMultipliers = 0;
            NonHQPMultipliers = 0;

            // both are filled when the log is loaded; let them grow as needed
            QSOCollection = new List<QSO>();
            QSODictionary = new Dictionary<string, List<QSO>>();
        }

        /// <summary>
        /// Call sign of the log owner.
        /// </summary>
        public string LogOwner { get; set; }

        /// <summary>
        /// Call sign of the operator.
        /// </summary>
        public string Operator { get; set; }

        /// <summary>
        /// Name of the operator.
        /// </summary>
        public string OperatorName { get; set; }

        /// <summary>
        /// The name the log sends: the header's "Name Sent:" line, or the first
        /// QSO's name when there is none (always in Cabrillo 3).
        /// </summary>
        public string NameSent { get; set; }

        /// <summary>
        /// Call sign of station.
        /// </summary>
        public string Station { get; set; }

        /// <summary>
        /// The header for this log.
        /// </summary>
        private LogHeader _LogHeader;
        public LogHeader LogHeader
        {
            get { return _LogHeader; }
            set
            {
                _LogHeader = value;
                LogOwner = _LogHeader.OperatorCallSign;
                if (_LogHeader.OperatorCategory == CategoryOperator.CheckLog)
                {
                    IsCheckLog = true;
                }

                // THIS NEEDs TO BE CORRECTED
                if (_LogHeader.OperatorCategory == CategoryOperator.SingleOp)
                {
                    SO2R = true;
                }

                ClaimedScore = LogHeader.ClaimedScore;
            }
        }

        public int Session { get; set; }

        public bool SO2R { get; set; }

        // used for scoring HQP and CWOpen band faults
        public bool IsSingleBand { get; set; }

        // used for scoring HQP mode faults
        public bool IsSingleMode { get; set; }

        /// <summary>
        /// List of all the QSOs in this log.
        /// </summary>
        public List<QSO> QSOCollection { get; set; }

        public Dictionary<string, List<QSO>> QSODictionary { get; set; }

        /// <summary>
        /// CW Open: QSOs outside the detected session. They get no credit and
        /// are not in QSOCollection; they are kept so they can be reported.
        /// </summary>
        public List<QSO> OutOfSessionQSOs { get; set; } = new List<QSO>();

        /// <summary>
        /// CW Open: the name sent on the first QSO of the session. Every QSO
        /// in the session must send this name.
        /// </summary>
        public string SessionSentName { get; set; }

        /// <summary>
        /// CW Open: QSOs in the session whose sent name is not SessionSentName.
        /// </summary>
        public List<QSO> SentNameMismatchQSOs { get; set; } = new List<QSO>();

        /// <summary>
        /// CW Open: the header NAME: line, upper case, or null when the log has none.
        /// </summary>
        public string HeaderName { get; set; }

        /// <summary>
        /// CW Open: the log has no NAME: line, or an empty one, so its sent name
        /// can't be checked. The log needs review.
        /// </summary>
        public bool HeaderNameMissing { get; set; }

        /// <summary>
        /// CW Open: QSOs in the session whose sent name is neither the whole
        /// header NAME: nor one word of it.
        /// </summary>
        public List<QSO> HeaderNameMismatchQSOs { get; set; } = new List<QSO>();

        /// <summary>
        /// HQP: the entity (district, state, province or DX) the log sends most often.
        /// A log covers one location, so every QSO should send it.
        /// </summary>
        public string SentEntity { get; set; }

        /// <summary>
        /// HQP: QSOs whose sent entity is not SentEntity.
        /// </summary>
        public List<QSO> SentEntityMismatchQSOs { get; set; } = new List<QSO>();

        /// <summary>
        /// Header lines with a value that is not a valid Cabrillo value, for example
        /// "CATEGORY-ASSISTED: YES". The log needs review.
        /// </summary>
        public List<string> HeaderProblems { get; set; } = new List<string>();

        /// <summary>
        /// Header lines worth mentioning that do not need review, for example a missing NAME: line.
        /// </summary>
        public List<string> HeaderNotes { get; set; } = new List<string>();

        /// <summary>
        /// The contest manager should look at this log before including it.
        /// The app does not exclude it or change its score, but analysis waits
        /// until the log is excluded or corrected and reloaded.
        /// </summary>
        public bool NeedsReview => SentNameMismatchQSOs.Count > 0 || HeaderNameMissing || HeaderNameMismatchQSOs.Count > 0
            || SentEntityMismatchQSOs.Count > 0 || HeaderProblems.Count > 0;

        /// <summary>
        /// Indicates the log meets the criteria necessary to be analysed.
        /// </summary>
        //private bool _IsValidLog;
        public bool IsValidLog { get; set; } = true;

        /// <summary>
        /// Indicates this is a check log and should not be scored.
        /// </summary>
        //private bool _IsCheckLog;
        public bool IsCheckLog { get; set; }

        #region Scoring

        public int ClaimedScore { get; set; }
        public int ActualScore { get; set; }
        public int PhoneTotal { get; set; }
        public int CWTotal { get; set; }
        public int DIGITotal { get; set; }

        #endregion

        #region Points and Multipliers

        // CWOpen
        public int CWOpenTotalMultipliers { get; set; }

        public int HQPMultipliers
        {
            get => hQPMultipliers; set
            {
                hQPMultipliers = value;
                HQPTotalMultipliers = nonHQPMultipliers + hQPMultipliers;
            }
        }

        public int NonHQPMultipliers
        {
            get => nonHQPMultipliers; set
            {
                nonHQPMultipliers = value;
                HQPTotalMultipliers = nonHQPMultipliers + hQPMultipliers;
            }
        }

        public int HQPTotalMultipliers { get; set; }

        // used for the HQP
        public int TotalPoints { get; set; }

        #endregion

        // for determining multipliers for HQP
        public bool IsHQPEntity { get; set; }

        /// <summary>
        /// Holds the soap box comment the log owner made
        /// </summary>
        //public string SoapBox { get; set; }

        private HashSet<string> _Entities = new HashSet<string>();
        public HashSet<string> Entities { get => _Entities; set => _Entities = value; }

        /// <summary>
        /// For printing multiplier list in reports.
        /// </summary>
        private SortedList<string, string> _EntitiesList = new SortedList<string, string>();
        private int hQPMultipliers;
        private int nonHQPMultipliers;

        public SortedList<string, string> EntitiesList { get => _EntitiesList; set => _EntitiesList = value; }

    } // end class
}
