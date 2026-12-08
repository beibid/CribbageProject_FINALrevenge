using System.Runtime.Serialization;

namespace CribbageRoyale.Contracts.FaultContracts
{
    /// <summary>
    /// Fault sent when a registration or verification operation is rejected.
    /// </summary>
    [DataContract]
    public class RegistrationFault
    {
        /// <summary>
        /// Reason why the operation was rejected.
        /// </summary>
        [DataMember]
        public RegistrationFailure Reason { get; set; }
    }
}
