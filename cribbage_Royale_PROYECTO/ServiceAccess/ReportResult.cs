using CribbageRoyale.Contracts.DataContracts;
using CribbageRoyale.Contracts.FaultContracts;

namespace cribbage_Royale_PROYECTO.ServiceAccess
{
    public class ReportResult
    {
        public ReportResult(ServiceFailureReason reason, ReportFailure? failure, ReportReceipt receipt)
        {
            Reason = reason;
            Failure = failure;
            Receipt = receipt;
        }

        public ServiceFailureReason Reason { get; }

        public ReportFailure? Failure { get; }

        public ReportReceipt Receipt { get; }

        public bool Succeeded
        {
            get { return Reason == ServiceFailureReason.None; }
        }
    }
}
