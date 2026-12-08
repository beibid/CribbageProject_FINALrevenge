using System.Runtime.Serialization;

namespace CribbageRoyale.Contracts.DataContracts
{
    /// <summary>
    /// Result of sending a report.
    /// </summary>
    [DataContract]
    public class ReportReceipt
    {
        /// <summary>
        /// Folio that identifies the report.
        /// </summary>
        [DataMember(IsRequired = true)]
        public string Folio { get; set; }

        /// <summary>
        /// True if the caller had already reported this player; in that case no new report is saved
        /// and Folio belongs to the existing report.
        /// </summary>
        [DataMember(IsRequired = true)]
        public bool WasAlreadyReported { get; set; }
    }
}
