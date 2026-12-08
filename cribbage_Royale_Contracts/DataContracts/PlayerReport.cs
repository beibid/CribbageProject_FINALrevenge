using System.Runtime.Serialization;

namespace CribbageRoyale.Contracts.DataContracts
{
    /// <summary>
    /// Report that a player sends about another player.
    /// </summary>
    [DataContract]
    public class PlayerReport
    {
        /// <summary>
        /// Account of the reported player.
        /// </summary>
        [DataMember(IsRequired = true)]
        public int ReportedAccountId { get; set; }

        /// <summary>
        /// Reason of the report.
        /// </summary>
        [DataMember(IsRequired = true)]
        public ReportReasonKind Reason { get; set; }

        /// <summary>
        /// Optional comment of 500 characters or less; an empty text if the player wrote none.
        /// </summary>
        [DataMember]
        public string Comment { get; set; }
    }
}
