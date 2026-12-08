using CribbageRoyale.Contracts.DataContracts;
using CribbageRoyale.Contracts.FaultContracts;

namespace cribbage_Royale_PROYECTO.ServiceAccess
{
    public class BlockResult
    {
        public BlockResult(ServiceFailureReason reason, BlockFailure? failure, BlockedPlayer[] blockedPlayers)
        {
            Reason = reason;
            Failure = failure;
            BlockedPlayers = blockedPlayers;
        }

        public ServiceFailureReason Reason { get; }

        public BlockFailure? Failure { get; }

        public BlockedPlayer[] BlockedPlayers { get; }

        public bool Succeeded
        {
            get { return Reason == ServiceFailureReason.None; }
        }
    }
}
