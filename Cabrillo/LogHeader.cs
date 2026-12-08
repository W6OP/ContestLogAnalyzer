using System;
using System.Collections.Generic;

namespace W6OP.ContestLogAnalyzer
{
    /// <summary>
    /// The header of a Cabrillo log. It is read once when the log is loaded
    /// (LogProcessor.BuildHeader) and never changes after that, so every
    /// property is read only and set by the constructor.
    /// </summary>
    [Serializable()]
    public sealed class LogHeader
    {
        public LogHeader(
            string logFileName,
            string version,
            string location,
            string qth,
            string country,
            string operatorCallSign,
            string operatorPrefix,
            string operatorSuffix,
            CategoryOperator operatorCategory,
            CategoryAssisted assisted,
            QSOBand band,
            CategoryPower power,
            QSOMode mode,
            CategoryStation station,
            CategoryTransmitter transmitter,
            int claimedScore,
            string club,
            ContestName contest,
            string createdBy,
            string primaryName,
            string nameSent,
            IReadOnlyList<string> operators,
            string soapBox,
            string callSignAsSent = null)
        {
            CallSignAsSent = callSignAsSent ?? operatorCallSign;
            LogFileName = logFileName;
            Version = version;
            Location = location;
            QTH = qth;
            Country = country;
            OperatorCallSign = operatorCallSign;
            OperatorPrefix = operatorPrefix;
            OperatorSuffix = operatorSuffix;
            OperatorCategory = operatorCategory;
            Assisted = assisted;
            Band = band;
            Power = power;
            Mode = mode;
            Station = station;
            Transmitter = transmitter;
            ClaimedScore = claimedScore;
            Club = club;
            Contest = contest;
            CreatedBy = createdBy;
            PrimaryName = primaryName;
            NameSent = nameSent;
            Operators = operators ?? Array.Empty<string>();
            SoapBox = soapBox;
        }

        public string LogFileName { get; }

        /// <summary>
        /// START-OF-LOG: value, for example 3.0.
        /// </summary>
        public string Version { get; }

        public string Location { get; }

        /// <summary>
        /// ADDRESS-STATE-PROVINCE: (Cabrillo 3 only).
        /// </summary>
        public string QTH { get; }

        /// <summary>
        /// ADDRESS-COUNTRY: (Cabrillo 3 only).
        /// </summary>
        public string Country { get; }

        public string OperatorCallSign { get; }
        // The CALLSIGN: line as written, upper case, before any prefix or suffix is
        // removed (WD6T/KH6 where OperatorCallSign is WD6T).
        public string CallSignAsSent { get; }

        public string OperatorPrefix { get; }

        public string OperatorSuffix { get; }

        public CategoryOperator OperatorCategory { get; }

        public CategoryAssisted Assisted { get; }

        public QSOBand Band { get; }

        public QSOMode Mode { get; }

        public CategoryPower Power { get; }

        public CategoryStation Station { get; }

        public CategoryTransmitter Transmitter { get; }

        public int ClaimedScore { get; }

        public string Club { get; }

        public ContestName Contest { get; }

        public string CreatedBy { get; }

        /// <summary>
        /// NAME: value, usually the operator's full name. NONE when missing.
        /// </summary>
        public string PrimaryName { get; }

        /// <summary>
        /// The "Name Sent:" header line, NONE when missing (always in Cabrillo 3).
        /// The name the log actually sends is ContestLog.NameSent.
        /// </summary>
        public string NameSent { get; }

        /// <summary>
        /// Every OPERATORS: line, whole.
        /// </summary>
        public IReadOnlyList<string> Operators { get; }

        /// <summary>
        /// The first SOAPBOX: line's value.
        /// </summary>
        public string SoapBox { get; }

    } // end class
}
/*
START-OF-LOG: 3.0
LOCATION: TN
CALLSIGN: K1GU
CATEGORY-OPERATOR: SINGLE-OP
CATEGORY-ASSISTED: ASSISTED
CATEGORY-BAND: ALL
CATEGORY-POWER: HIGH
CATEGORY-MODE: CW
CATEGORY-STATION: FIXED
CATEGORY-TRANSMITTER: ONE
CLAIMED-SCORE: 48411
CLUB: Tennessee Contest Group
CONTEST: CW Open
CREATED-BY: WriteLog V10.74J
NAME: Ned Swartz
ADDRESS: 205 W Vinegar Valley Rd
ADDRESS: Friendsville, TN  37737-2435
ADDRESS: USA
OPERATORS: K1GU
SOAPBOX:
*/
