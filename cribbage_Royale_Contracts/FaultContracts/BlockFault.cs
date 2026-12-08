using System.Runtime.Serialization;

namespace CribbageRoyale.Contracts.FaultContracts
{
    /// <summary>
    /// Fault sent when a block or unblock request is rejected.
    /// </summary>
    [DataContract]
    public class BlockFault
    {
        /// <summary>
        /// Reason why the request was rejected.
        /// </summary>
        [DataMember]
        public BlockFailure Reason { get; set; }
    }
}
