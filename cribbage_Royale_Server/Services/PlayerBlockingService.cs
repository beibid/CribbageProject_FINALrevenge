using System.Linq;
using System.ServiceModel;
using cribbage_Royale_DataAccess.DataAccess;
using CribbageRoyale.Contracts.DataContracts;
using CribbageRoyale.Contracts.FaultContracts;
using CribbageRoyale.Contracts.ServiceContracts;
using CribbageRoyale.Exceptions;
using CribbageRoyale.Server.Faults;
using CribbageRoyale.Server.Projection;
using CribbageRoyale.Server.Sessions;
using Microsoft.Extensions.Logging;

namespace CribbageRoyale.Server.Services
{
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.PerCall)]
    public class PlayerBlockingService : IPlayerBlocking
    {
        private const int FirstRegisteredAccountId = 1;

        private readonly CallerSession _callerSession;
        private readonly IBlockRepository _blockRepository;
        private readonly IPlayerProfileRepository _profileRepository;
        private readonly ILogger _logger;

        public PlayerBlockingService(
            CallerSession callerSession,
            IBlockRepository blockRepository,
            IPlayerProfileRepository profileRepository,
            ILogger logger)
        {
            _callerSession = callerSession;
            _blockRepository = blockRepository;
            _profileRepository = profileRepository;
            _logger = logger;
        }

        public void BlockPlayer(int accountId)
        {
            SessionIdentity caller = _callerSession.RequireRegisteredAccount();
            EnsureAccountIdIsValid(accountId);
            EnsureIsOtherAccount(caller.AccountId, accountId);

            try
            {
                EnsureAccountIsAvailable(_profileRepository.IsAccountAvailable(accountId));
                _blockRepository.BlockPlayer(caller.AccountId, accountId);
            }
            catch (DataAccessException dataAccessException)
            {
                throw BuildServiceFault(
                    dataAccessException,
                    "The player could not be blocked. CorrelationId: {CorrelationId}.");
            }
        }

        public void UnblockPlayer(int accountId)
        {
            SessionIdentity caller = _callerSession.RequireRegisteredAccount();
            EnsureAccountIdIsValid(accountId);

            try
            {
                _blockRepository.UnblockPlayer(caller.AccountId, accountId);
            }
            catch (DataAccessException dataAccessException)
            {
                throw BuildServiceFault(
                    dataAccessException,
                    "The player could not be unblocked. CorrelationId: {CorrelationId}.");
            }
        }

        public BlockedPlayer[] GetBlockedPlayers()
        {
            SessionIdentity caller = _callerSession.RequireRegisteredAccount();
            BlockedPlayer[] blockedPlayers;

            try
            {
                blockedPlayers = _blockRepository.GetBlockedPlayers(caller.AccountId)
                    .Select(RecordProjection.BuildBlockedPlayer)
                    .ToArray();
            }
            catch (DataAccessException dataAccessException)
            {
                throw BuildServiceFault(
                    dataAccessException,
                    "The blocked players could not be queried. CorrelationId: {CorrelationId}.");
            }

            return blockedPlayers;
        }

        private void EnsureAccountIdIsValid(int accountId)
        {
            if (accountId < FirstRegisteredAccountId)
            {
                throw BuildBlockFault(BlockFailure.InvalidAccountId);
            }
        }

        private void EnsureIsOtherAccount(int callerAccountId, int accountId)
        {
            if (accountId == callerAccountId)
            {
                throw BuildBlockFault(BlockFailure.CannotTargetSelf);
            }
        }

        private void EnsureAccountIsAvailable(bool isAvailable)
        {
            if (!isAvailable)
            {
                throw BuildBlockFault(BlockFailure.AccountUnavailable);
            }
        }

        private FaultException<BlockFault> BuildBlockFault(BlockFailure reason)
        {
            BlockFault fault = new BlockFault();
            fault.Reason = reason;

            _logger.LogInformation(
                "A block request was rejected. Reason: {Reason}.",
                reason);

            return new FaultException<BlockFault>(fault, reason.ToString());
        }

        private FaultException<ServiceFault> BuildServiceFault(DataAccessException dataAccessException, string message)
        {
            FaultException<ServiceFault> faultException =
                ServiceFaultBuilder.Build(ServiceFaultCode.DataAccessFailure);

            _logger.LogError(dataAccessException, message, faultException.Detail.CorrelationId);

            return faultException;
        }
    }
}
