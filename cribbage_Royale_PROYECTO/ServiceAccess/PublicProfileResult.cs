using CribbageRoyale.Contracts.DataContracts;
using CribbageRoyale.Contracts.FaultContracts;

namespace cribbage_Royale_PROYECTO.ServiceAccess
{
    public class PublicProfileResult
    {
        public PublicProfileResult(ServiceFailureReason reason, ProfileFailure? failure, PublicProfile profile)
        {
            Reason = reason;
            Failure = failure;
            Profile = profile;
        }

        public ServiceFailureReason Reason { get; }

        public ProfileFailure? Failure { get; }

        public PublicProfile Profile { get; }

        public bool Succeeded
        {
            get { return Reason == ServiceFailureReason.None; }
        }
    }
}
