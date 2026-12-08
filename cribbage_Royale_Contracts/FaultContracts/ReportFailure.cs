using System.Runtime.Serialization;

namespace CribbageRoyale.Contracts.FaultContracts
{
    /// <summary>
    /// Reason why a report was rejected.
    /// </summary>
    [DataContract]
    public enum ReportFailure
    {
        /// <summary>
        /// The account identifier is not valid.
        /// </summary>
        [EnumMember]
        InvalidAccountId = 0,

        /// <summary>
        /// The caller tried to report their own account.
        /// </summary>
        [EnumMember]
        CannotTargetSelf = 1,

        /// <summary>
        /// The reported account does not exist or is not verified.
        /// </summary>
        [EnumMember]
        AccountUnavailable = 2,

        /// <summary>
        /// The report is missing or its reason is not a known value.
        /// </summary>
        [EnumMember]
        InvalidReason = 3,

        /// <summary>
        /// The comment is longer than 500 characters.
        /// </summary>
        [EnumMember]
        CommentTooLong = 4
    }
}
