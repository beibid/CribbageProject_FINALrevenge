using System.Runtime.Serialization;

namespace CribbageRoyale.Contracts.FaultContracts
{
    /// <summary>
    /// Reason why a block or unblock request was rejected.
    /// </summary>
    [DataContract]
    public enum BlockFailure
    {
        /// <summary>
        /// The account identifier is not valid.
        /// </summary>
        [EnumMember]
        InvalidAccountId = 0,

        /// <summary>
        /// The caller tried to block their own account.
        /// </summary>
        [EnumMember]
        CannotTargetSelf = 1,

        /// <summary>
        /// The account to block does not exist or is not verified.
        /// </summary>
        [EnumMember]
        AccountUnavailable = 2
    }
}
