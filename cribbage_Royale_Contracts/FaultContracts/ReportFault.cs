using System.Runtime.Serialization;

namespace CribbageRoyale.Contracts.FaultContracts
{
    /// <summary>
    /// Fault sent when a report is rejected.
    /// </summary>
    [DataContract]
    public class ReportFault
    {
        /// <summary>
        /// Reason why the report was rejected.
        /// </summary>
        [DataMember]
        public ReportFailure Reason { get; set; }
    }
}
