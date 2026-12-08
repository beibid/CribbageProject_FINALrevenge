using System.Threading.Tasks;
using CribbageRoyale.Contracts.DataContracts;
using CribbageRoyale.Contracts.FaultContracts;
using CribbageRoyale.Contracts.ServiceContracts;
using Microsoft.Extensions.Logging;

namespace cribbage_Royale_PROYECTO.ServiceAccess
{
    public class PlayerBlockingClient
    {
        private const string EndpointName = "PlayerBlockingEndpoint";

        private readonly BusinessServiceInvoker<IPlayerBlocking, BlockFault, BlockFailure> _invoker;

        public PlayerBlockingClient(ILogger logger)
        {
            _invoker = new BusinessServiceInvoker<IPlayerBlocking, BlockFault, BlockFailure>(
                EndpointName,
                fault => fault.Reason,
                logger);
        }

        public Task<BlockResult> BlockPlayerAsync(string sessionToken, int accountId)
        {
            return Task.Run(() => _invoker.Execute(
                sessionToken,
                channel => BlockPlayer(channel, accountId),
                BuildFailedResult));
        }

        public Task<BlockResult> UnblockPlayerAsync(string sessionToken, int accountId)
        {
            return Task.Run(() => _invoker.Execute(
                sessionToken,
                channel => UnblockPlayer(channel, accountId),
                BuildFailedResult));
        }

        public Task<BlockResult> GetBlockedPlayersAsync(string sessionToken)
        {
            return Task.Run(() => _invoker.Execute(
                sessionToken,
                channel => BuildSucceededResult(channel.GetBlockedPlayers()),
                BuildFailedResult));
        }

        private BlockResult BlockPlayer(IPlayerBlocking channel, int accountId)
        {
            channel.BlockPlayer(accountId);

            return BuildSucceededResult(new BlockedPlayer[0]);
        }

        private BlockResult UnblockPlayer(IPlayerBlocking channel, int accountId)
        {
            channel.UnblockPlayer(accountId);

            return BuildSucceededResult(new BlockedPlayer[0]);
        }

        private BlockResult BuildSucceededResult(BlockedPlayer[] blockedPlayers)
        {
            return new BlockResult(ServiceFailureReason.None, null, blockedPlayers);
        }

        private BlockResult BuildFailedResult(ServiceFailureReason reason, BlockFailure? failure)
        {
            return new BlockResult(reason, failure, new BlockedPlayer[0]);
        }
    }
}
