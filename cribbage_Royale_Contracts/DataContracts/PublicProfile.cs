using System;
using System.Runtime.Serialization;

namespace CribbageRoyale.Contracts.DataContracts
{
    /// <summary>
    /// Profile data of another player, as seen by the player who owns the session.
    /// </summary>
    [DataContract]
    public class PublicProfile
    {
        /// <summary>
        /// Account, username and display name of the player.
        /// </summary>
        [DataMember(IsRequired = true)]
        public AccountReference Account { get; set; }

        /// <summary>
        /// Date the account was registered, in UTC.
        /// </summary>
        [DataMember(IsRequired = true)]
        public DateTime RegisteredAtUtc { get; set; }

        /// <summary>
        /// Number of matches played.
        /// </summary>
        [DataMember(IsRequired = true)]
        public int MatchesPlayed { get; set; }

        /// <summary>
        /// Number of matches won.
        /// </summary>
        [DataMember(IsRequired = true)]
        public int Wins { get; set; }

        /// <summary>
        /// Percentage of matches won, from 0 to 100, rounded to two decimals.
        /// </summary>
        [DataMember(IsRequired = true)]
        public decimal WinPercentage { get; set; }

        /// <summary>
        /// Skill level of the player.
        /// </summary>
        [DataMember(IsRequired = true)]
        public int SkillLevel { get; set; }

        /// <summary>
        /// Relationship between the caller and the player.
        /// </summary>
        [DataMember(IsRequired = true)]
        public RelationshipKind Relationship { get; set; }

        /// <summary>
        /// Identifier of the pending friend request between both players when the relationship is
        /// RequestSent or RequestReceived; 0 otherwise.
        /// </summary>
        [DataMember(IsRequired = true)]
        public long PendingRequestId { get; set; }
    }
}
