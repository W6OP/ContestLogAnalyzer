using System;
using System.Collections.Generic;

namespace W6OP.ContestLogAnalyzer
{
    [Serializable()]
    public class QSO
    {
        /// <summary>
        /// Constructor.
        /// </summary>
        public QSO()
        {
            QsoID = Convert.ToBase64String(Guid.NewGuid().ToByteArray());
        }

        #region Common Fields

        private bool qsoIsDupe = false;
        private DateTime qsoDateTime;
        private string frequency;
        private QSOMode mode;

        #endregion

        #region Common Properties
        public string QsoID { get; set; }
        // Indicates a log for this call does not exist
        public bool NoMatchingLog { get; set; }
        public bool IsUniqueCall { get; set; }
        // HQP: the contact sent a grid and QRZ.com has no record of the call
        public bool ContactNotOnQrz { get; set; }
        // HQP: the contact sent a grid and no US state or Canadian province was found
        // for it; the grid is kept as its entity and it earns no multiplier
        public bool ContactLocationUnknown { get; set; }
        // HQP: the contact sent a grid and the QRZ.com lookup failed (not logged on,
        // no network), so its state may be unknown only because of that
        public bool ContactQrzLookupFailed { get; set; }
        // Indicates a QSO this operator does not get credit for but others do.
        public bool IsXQSO { get; set; }
        // The QSO counts toward this log's QSOs, points and multipliers: it is valid
        // (or valid but listed for review) and not an X-QSO.
        public bool CountsForScore => (Status == QSOStatus.ValidQSO || Status == QSOStatus.ReviewQSO) && !IsXQSO;
        // The log reference for a particuler QSO.
        // TODO: could use the parent log ID instead of a pointer to the log - what would I gain?
        public ContestLog ParentLog { get; set; }
        // The reason a qso was rejected.
        // TODO: change to a collection as there could be multiple reasons
        // starts at None: Band is RejectReason's first value, so the default (0)
        // would give every new QSO the reason Band (until 3.0.10 it did)
        public RejectReason ReasonRejected { get; set; } = RejectReason.None;
        // The status of the QSO.
        public QSOStatus Status { get; set; }
        // The QSO in another log that matches this QSO.
        // TODO: this could be just the QSOID or the string of the actual QSO text instead
        public QSO MatchingQSO { get; set; }
        // TODO: this could be just the QSOID or the string of the actual QSO text instead (RawQSO)
        public QSO FirstMatchingQSO { get; set; }
        // TODO: should this just be a list of ID's?
        public List<QSO> NearestMatches { get; set; } = new List<QSO>();
        // This means an earlier QSO matched this one.
        public bool HasBeenMatched { get; set; }
        // This property allows the rejected qso report to know there are duplicates of this call
        // It will only be true if it is the qso counted as the valid qso not the dupe
        public bool QSOHasDupes { get; set; }
        // Indicates this has been printed.
        // TODO: why is this important?
        public bool HasBeenPrinted { get; set; }
        // This incorporates two fields, QSO Date and QSO Time
        // CHANGE TO DATE AND TIME LATER
        // ARE THESE REALLY NEEDED SINCE WE HAVE COMBINDED DATE/TIME
        // </summary>
        public string QsoDate
        {
            get { return qsoDate; }
            set { qsoDate = value; qsoDateTimeIsParsed = false; }
        }

        public string QsoTime
        {
            get { return qsoTime; }
            set { qsoTime = value; qsoDateTimeIsParsed = false; }
        }

        private string qsoDate;
        private string qsoTime;
        private bool qsoDateTimeIsParsed;

        // Date/Time of the QSO. Parsed from QsoDate and QsoTime the first time it
        // is read, not on every read: sorting by time reads it many times.
        public DateTime QSODateTime
        {
            get
            {
                if (!qsoDateTimeIsParsed)
                {
                    string qtime = QsoTime.Insert(2, ":");

                    DateTime.TryParse(QsoDate + " " + qtime, out qsoDateTime);
                    qsoDateTimeIsParsed = true;
                }

                return qsoDateTime;
            }
        }

        // Marks this qso as a duplicate QSO.
        public bool IsDuplicateMatch
        {
            get
            {
                return qsoIsDupe;
            }
            set
            {
                // don't override other reject reasons
                if (value == true && Status == QSOStatus.ValidQSO)
                {
                    // .Where(q => q.IsDuplicateMatch == true).ToList()
                    qsoIsDupe = true;
                    ReasonRejected = RejectReason.DuplicateQSO;
                    Status = QSOStatus.InvalidQSO;     
                }
                else
                {
                    if (ReasonRejected == RejectReason.DuplicateQSO)
                    {
                        qsoIsDupe = false;
                        ReasonRejected = RejectReason.None;
                        Status = QSOStatus.ValidQSO;
                    }
                }
            }
        }

        // The operators call sign is invalid for this QSO
        public bool IsIncorrectOperatorCall
        {
            set
            {
                if (value == true)
                {
                    ReasonRejected = RejectReason.InvalidCall;
                    Status = QSOStatus.InvalidQSO;
                }
                else
                {
                    if (ReasonRejected == RejectReason.InvalidCall)
                    {
                        ReasonRejected = RejectReason.None;
                        Status = QSOStatus.ValidQSO;
                    }
                }
            }
        }

        // The call does not match the call sign in the other log
        public bool CallIsBusted
        {
            set
            {
                if (value == true)
                {
                    ReasonRejected = RejectReason.BustedCallSign;
                    Status = QSOStatus.InvalidQSO;
                }
                else
                {
                    if (ReasonRejected == RejectReason.BustedCallSign)
                    {
                        ReasonRejected = RejectReason.None;
                        Status = QSOStatus.ValidQSO;
                    }
                }
            }
        }

        // HQP: the other station sent a log and this QSO is not in it
        public bool IsNotInLog
        {
            set
            {
                if (value == true)
                {
                    ReasonRejected = RejectReason.NotInLog;
                    Status = QSOStatus.InvalidQSO;
                }
                else
                {
                    if (ReasonRejected == RejectReason.NotInLog)
                    {
                        ReasonRejected = RejectReason.None;
                        Status = QSOStatus.ValidQSO;
                    }
                }
            }
        }

        // Call sign of the operator.
        public string OperatorCall { get; set; }
        // Name of the operator.
        public string OperatorName { get; set; }
        // Call sign of the contact.
        public string ContactCall { get; set; }
        public string ContactName { get; set; }
        public string ContactGrid { get; set; }
        // This is the call that he should have copied.
        public string BustedCallGuess { get; set; }

        // Band the QSO was on.
        public int Band { get; set; }
        // Frequency of the exchange - may only need band.
        public string Frequency
        {
            get { return frequency; }
            set
            {
                frequency = value;
                Band = Utility.ConvertFrequencyToBand(Convert.ToDouble(frequency));
            }
        }

        // Indicates this QSO is the first one worked in this session and therefore a multiplier.
        public bool IsMultiplier { get; set; }
       

        // Mode used for the QSO.
        // Move Mode setting logic here
        public QSOMode Mode
        {
            get { return mode; }
            set
            {
                mode = value;
                SetHQPPoints();
            }
        }

        /// <summary>
        /// Keep the original mode for the multiplier report section.
        /// </summary>
        public string OriginalMode { get; set; }

        #endregion

        #region CWOpen Fields

        private bool sessionIsValid = true;

        #endregion

        #region CWOpen Properties

        public bool IsIncorrectBand
        {
            get { return isIncorrectBandHQP; }
            set
            {
                isIncorrectBandHQP = value;
                if (isIncorrectBandHQP == true)
                {
                    ReasonRejected = RejectReason.Band;
                    Status = QSOStatus.InvalidQSO;
                }
                else
                {
                    if (ReasonRejected == RejectReason.Band)
                    {
                        ReasonRejected = RejectReason.None;
                        Status = QSOStatus.ValidQSO;
                    }
                }
            }
        }

        public bool IsIncorrectMode
        {
            get { return isIncorrectModeHQP; }
            set
            {
                isIncorrectModeHQP = value;
                if (value == true)
                {
                    ReasonRejected = RejectReason.Mode;
                    Status = QSOStatus.InvalidQSO;
                }
                else
                {
                    if (ReasonRejected == RejectReason.Mode)
                    {
                        ReasonRejected = RejectReason.None;
                        Status = QSOStatus.ValidQSO;
                    }
                }
            }
        }

        // The operators name does not match for this QSO.
        public bool IsIncorrectOperatorName
        {
            set
            {
                if (value == true)
                {
                    ReasonRejected = RejectReason.OperatorName;
                    Status = QSOStatus.InvalidQSO;
                }
                else
                {
                    if (ReasonRejected == RejectReason.OperatorName)
                    {
                        ReasonRejected = RejectReason.None;
                        Status = QSOStatus.ValidQSO;
                    }
                }
            }
        }

        public bool IsIncorrectContactName
        {
            set
            {
                if (value == true)
                {
                    ReasonRejected = RejectReason.ContactName;
                    Status = QSOStatus.InvalidQSO;
                }
                else
                {
                    if (ReasonRejected == RejectReason.ContactName)
                    {
                        ReasonRejected = RejectReason.None;
                        Status = QSOStatus.ValidQSO;
                    }
                }
            }
        }

        // Lists the incorrect name if available.
        public string IncorrectValueMessage { get; set; }

        // The sent serial number.
        public int SentSerialNumber { get; set; }

        public int ReceivedSerialNumber { get; set; }

        // The serial number does not match the other log.
        public bool IsIncorrectSerialNumber
        {
            set
            {
                if (value == true)
                {
                    ReasonRejected = RejectReason.SerialNumber;
                    Status = QSOStatus.InvalidQSO;
                }
                else
                {
                    if (ReasonRejected == RejectReason.SerialNumber)
                    {
                        ReasonRejected = RejectReason.None;
                        Status = QSOStatus.ValidQSO;
                    }
                }
            }
        }

        // This QSO belongs to the current session.
        public bool SessionIsValid
        {
            get { return sessionIsValid; }
            set
            {
                sessionIsValid = value;
                if (value == false)
                {
                    ReasonRejected = RejectReason.InvalidSession;
                    Status = QSOStatus.InvalidQSO;
                }
                else
                {
                    if (ReasonRejected == RejectReason.InvalidSession)
                    {
                        ReasonRejected = RejectReason.None;
                        Status = QSOStatus.ValidQSO;
                    }
                }
            }
        }
        #endregion

        #region HQP Fields

        private bool isInvalidEntityHQP = false;
        private bool isIncorrectBandHQP = false;
        private bool isIncorrectModeHQP = false;
        #endregion

        #region HQP Properties

        // the raw text of the qso line
        public string RawQSO { get; set; }
        public string OperatorPrefix { get; set; }
        public string OperatorSuffix { get; set; }
        public string ContactPrefix { get; set; }
        public string ContactSuffix { get; set; }
        // the contact call as logged, with any /KH6, /P and so on; ContactCall has them removed
        public string ContactCallAsLogged { get; set; }
        public string SentReport { get; set; }
        public string ReceivedReport { get; set; }
        // Lists the incorrect entity if available.
        public string IncorrectDXEntityMessage { get; set; }
        // Actual country of the operator.
        public string OperatorCountry { get; set; }
        // Operator entity as defined by HQP
        // Length is 2 characters for US and Canada
        // or 3 characters if it is a HQP entity
        // This is equivalent to the Operator Name for the CWOpen
        public string OperatorEntity { get; set; }
        // The real or top level country of the  contact or DX station
        // This is the long name. Cannot be null!
        public string ContactCountry { get; set; }
        // The entity does not match this QSO.
        public bool IsInvalidEntity
        {
            set
            {
                isInvalidEntityHQP = value;
                if (value == true)
                {
                    ReasonRejected = RejectReason.InvalidEntity;
                    Status = QSOStatus.InvalidQSO;
                }
                else
                {
                    if (ReasonRejected == RejectReason.InvalidEntity)
                    {
                        ReasonRejected = RejectReason.None;
                        Status = QSOStatus.ValidQSO;
                    }
                }
            }
            get
            {
                return isInvalidEntityHQP;
            }
        }

        // The entity does not match this QSO.
        public bool IsInvalidSentEntity
        {
            set
            {
                if (value == true)
                {
                    ReasonRejected = RejectReason.InvalidSentEntity;
                    Status = QSOStatus.InvalidQSO;
                }
                else
                {
                    if (ReasonRejected == RejectReason.InvalidSentEntity)
                    {
                        ReasonRejected = RejectReason.None;
                        Status = QSOStatus.ValidQSO;
                    }
                }
            }
        }

        // Contact country - HQP - This can be state or Canadian province 2 letter code
        // or 3 letter HQP entity code
        // This is equivalent to the Contact Name for the CWOpen
        public string ContactEntity { get; set; }
        public int HQPPoints { get; set; }
        public bool IsHQPEntity { get; set; }

        #endregion

        #region Methods

        // determine points by mode for the HQP
        private void SetHQPPoints()
        {
            try
            {
                HQPPoints = mode switch
                {
                    QSOMode.CW => 3,
                    QSOMode.RTTY => 3,
                    QSOMode.RY => 3,
                    QSOMode.DIGI => 3,
                    QSOMode.DG => 3,
                    QSOMode.PH => 2,
                    QSOMode.SSB => 2,
                    _ => 0,
                };
            }
            catch (Exception)
            {
                throw new Exception("The mode " + Mode + " is not valid for this contest.");
            };
        }

        #endregion
    } // end class
}
