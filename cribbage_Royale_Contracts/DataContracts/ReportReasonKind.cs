using System.Runtime.Serialization;

namespace CribbageRoyale.Contracts.DataContracts
{
    /// <summary>
    /// Reason given by a player to report another player.
    /// </summary>
    [DataContract]
    public enum ReportReasonKind
    {
        /// <summary>
        /// Rude or abusive behavior.
        /// </summary>
        [EnumMember]
        Misconduct = 0,

        /// <summary>
        /// The player is suspected of cheating.
        /// </summary>
        [EnumMember]
        Cheating = 1,

        /// <summary>
        /// The username or display name is offensive.
        /// </summary>
        [EnumMember]
        OffensiveName = 2
    }
}
