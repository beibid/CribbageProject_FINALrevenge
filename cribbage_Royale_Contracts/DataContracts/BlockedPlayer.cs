using System;
using System.Runtime.Serialization;

namespace CribbageRoyale.Contracts.DataContracts
{
    /// <summary>
    /// Player blocked by the caller.
    /// </summary>
    [DataContract]
    public class BlockedPlayer
    {
        /// <summary>
        /// Blocked account.
        /// </summary>
        [DataMember(IsRequired = true)]
        public AccountReference Account { get; set; }

        /// <summary>
        /// Date and time, in UTC, when the player was blocked.
        /// </summary>
        [DataMember(IsRequired = true)]
        public DateTime BlockedAtUtc { get; set; }
    }
}
