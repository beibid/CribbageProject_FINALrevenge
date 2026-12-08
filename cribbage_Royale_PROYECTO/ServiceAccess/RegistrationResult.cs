using CribbageRoyale.Contracts.FaultContracts;

namespace cribbage_Royale_PROYECTO.ServiceAccess
{
    public class RegistrationResult
    {
        public RegistrationResult(ServiceFailureReason reason, RegistrationFailure? failure, bool isCodeSent)
        {
            Reason = reason;
            Failure = failure;
            IsCodeSent = isCodeSent;
        }

        public ServiceFailureReason Reason { get; }

        public RegistrationFailure? Failure { get; }

        public bool IsCodeSent { get; }

        public bool Succeeded
        {
            get { return Reason == ServiceFailureReason.None; }
        }
    }
}
