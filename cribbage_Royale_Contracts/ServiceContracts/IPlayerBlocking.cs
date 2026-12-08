using System.ServiceModel;
using CribbageRoyale.Contracts.DataContracts;
using CribbageRoyale.Contracts.FaultContracts;

namespace CribbageRoyale.Contracts.ServiceContracts
{
    /// <summary>
    /// Blocking of other players. Requires a registered account session, sent in the SessionToken
    /// header.
    /// </summary>
    [ServiceContract]
    public interface IPlayerBlocking
    {
        /// <summary>
        /// Blocks another player and, in the same transaction, removes the friendship and the pending
        /// friend requests between both accounts. The blocked player is not notified. Blocking a player
        /// that is already blocked does nothing.
        /// </summary>
        /// <param name="accountId">Account to block.</param>
        /// <exception cref="FaultException{BlockFault}">The account is not valid or not available, or it
        /// is the caller's account.</exception>
        /// <exception cref="FaultException{SessionFault}">The token is missing, invalid, or belongs to a
        /// guest.</exception>
        /// <exception cref="FaultException{ServiceFault}">The server could not save the block.</exception>
        [OperationContract]
        [FaultContract(typeof(BlockFault))]
        [FaultContract(typeof(SessionFault))]
        [FaultContract(typeof(ServiceFault))]
        void BlockPlayer(int accountId);

        /// <summary>
        /// Unblocks a player. Unblocking a player that is not blocked does nothing.
        /// </summary>
        /// <param name="accountId">Account to unblock.</param>
        /// <exception cref="FaultException{BlockFault}">The account identifier is not valid.</exception>
        /// <exception cref="FaultException{SessionFault}">The token is missing, invalid, or belongs to a
        /// guest.</exception>
        /// <exception cref="FaultException{ServiceFault}">The server could not remove the block.</exception>
        [OperationContract]
        [FaultContract(typeof(BlockFault))]
        [FaultContract(typeof(SessionFault))]
        [FaultContract(typeof(ServiceFault))]
        void UnblockPlayer(int accountId);

        /// <summary>
        /// Gets the players blocked by the caller, most recent first.
        /// </summary>
        /// <returns>The blocked players; empty when there are none.</returns>
        /// <exception cref="FaultException{SessionFault}">The token is missing, invalid, or belongs to a
        /// guest.</exception>
        /// <exception cref="FaultException{ServiceFault}">The server could not query the blocked
        /// players.</exception>
        [OperationContract]
        [FaultContract(typeof(SessionFault))]
        [FaultContract(typeof(ServiceFault))]
        BlockedPlayer[] GetBlockedPlayers();
    }
}
