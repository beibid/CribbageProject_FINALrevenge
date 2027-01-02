using System.Collections.Generic;
using System.ServiceModel;
using CribbageRoyale.Contracts.DataContracts;
using CribbageRoyale.Contracts.FaultContracts;
using CribbageRoyale.Contracts.ServiceContracts;
using CribbageRoyale.Exceptions;
using CribbageRoyale.Rules;
using CribbageRoyale.Server.Connections;
using CribbageRoyale.Server.Faults;
using CribbageRoyale.Server.Matches;
using CribbageRoyale.Server.Sessions;
using Microsoft.Extensions.Logging;

namespace CribbageRoyale.Server.Services
{
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.PerCall)]
    public class MatchInvitationService : IMatchInvitation
    {
        private const int FirstRegisteredAccountId = 1;
        private const string InvitationFailureMessage =
            "The match invitation could not be processed. CorrelationId: {CorrelationId}.";

        private readonly MatchInvitationServices _services;
        private readonly ILogger _logger;

        public MatchInvitationService(MatchInvitationServices services, ILogger logger)
        {
            _services = services;
            _logger = logger;
        }

        public MatchInvitation SendInvitation(int accountId)
        {
            SessionIdentity caller = _services.CallerSession.RequireRegisteredAccount();
            MatchInvitation invitation;

            try
            {
                EnsureTargetIsValid(caller.AccountId, accountId);
                EnsureRelationshipAllowsInvitation(caller.AccountId, accountId);
                EnsureBothArePlayable(caller.AccountId, accountId);

                invitation = CreateInvitation(caller.AccountId, accountId);
                Deliver(accountId, invitation);
            }
            catch (DataAccessException dataAccessException)
            {
                throw ServiceFaultBuilder.BuildDataAccessFault(
                    _logger,
                    dataAccessException,
                    InvitationFailureMessage);
            }

            return invitation;
        }

        public void RespondToInvitation(long invitationId, bool accepted)
        {
            SessionIdentity caller = _services.CallerSession.RequireRegisteredAccount();
            PendingInvitation invitation = TakeReceivedInvitation(invitationId, caller.AccountId);

            try
            {
                Answer(invitation, accepted);
            }
            catch (DataAccessException dataAccessException)
            {
                throw ServiceFaultBuilder.BuildDataAccessFault(
                    _logger,
                    dataAccessException,
                    InvitationFailureMessage);
            }
        }

        public void CancelInvitation(long invitationId)
        {
            SessionIdentity caller = _services.CallerSession.RequireRegisteredAccount();
            PendingInvitation invitation = TakeSentInvitation(invitationId, caller.AccountId);

            try
            {
                NotifyWithdrawn(invitation);
            }
            catch (DataAccessException dataAccessException)
            {
                throw ServiceFaultBuilder.BuildDataAccessFault(
                    _logger,
                    dataAccessException,
                    InvitationFailureMessage);
            }
        }

        private void EnsureTargetIsValid(int senderAccountId, int recipientAccountId)
        {
            if (recipientAccountId < FirstRegisteredAccountId)
            {
                throw InvitationFaultBuilder.Build(InvitationFailure.InvalidAccountId);
            }

            if (recipientAccountId == senderAccountId)
            {
                throw InvitationFaultBuilder.Build(InvitationFailure.CannotInviteSelf);
            }
        }

        private void EnsureRelationshipAllowsInvitation(int senderAccountId, int recipientAccountId)
        {
            if (_services.FriendshipRepository.HasBlock(senderAccountId, recipientAccountId))
            {
                throw InvitationFaultBuilder.Build(InvitationFailure.BlockedRelationship);
            }

            if (!_services.FriendshipRepository.AreFriends(senderAccountId, recipientAccountId))
            {
                throw InvitationFaultBuilder.Build(InvitationFailure.FriendshipNotFound);
            }
        }

        private void EnsureBothArePlayable(int senderAccountId, int recipientAccountId)
        {
            if (_services.MatchRooms.IsInMatch(senderAccountId))
            {
                throw InvitationFaultBuilder.Build(InvitationFailure.CallerBusy);
            }

            if (_services.MatchRooms.IsInMatch(recipientAccountId))
            {
                throw InvitationFaultBuilder.Build(InvitationFailure.RecipientBusy);
            }
        }

        private MatchInvitation CreateInvitation(int senderAccountId, int recipientAccountId)
        {
            PendingInvitation pending;

            if (!_services.InvitationRegistry.TryCreate(senderAccountId, recipientAccountId, out pending))
            {
                throw InvitationFaultBuilder.Build(InvitationFailure.InvitationAlreadySent);
            }

            return BuildInvitation(pending);
        }

        private MatchInvitation BuildInvitation(PendingInvitation pending)
        {
            return _services.StateProjection.BuildMatchInvitation(
                pending.InvitationId,
                pending.SenderAccountId,
                pending.RecipientAccountId);
        }

        private void Deliver(int recipientAccountId, MatchInvitation invitation)
        {
            bool delivered = _services.PlayerChannel.TrySendNotification(
                recipientAccountId,
                callback => callback.MatchInvitationReceived(invitation));

            if (!delivered)
            {
                TakeBack(invitation.InvitationId, recipientAccountId);

                throw InvitationFaultBuilder.Build(InvitationFailure.RecipientUnavailable);
            }
        }

        private void TakeBack(long invitationId, int recipientAccountId)
        {
            PendingInvitation discarded;

            _services.InvitationRegistry.TryTake(
                invitationId,
                pending => pending.RecipientAccountId == recipientAccountId,
                out discarded);
        }

        private PendingInvitation TakeReceivedInvitation(long invitationId, int recipientAccountId)
        {
            PendingInvitation invitation;

            bool taken = _services.InvitationRegistry.TryTake(
                invitationId,
                pending => pending.RecipientAccountId == recipientAccountId,
                out invitation);

            if (!taken)
            {
                throw InvitationFaultBuilder.Build(InvitationFailure.InvitationNotFound);
            }

            return invitation;
        }

        private PendingInvitation TakeSentInvitation(long invitationId, int senderAccountId)
        {
            PendingInvitation invitation;

            bool taken = _services.InvitationRegistry.TryTake(
                invitationId,
                pending => pending.SenderAccountId == senderAccountId,
                out invitation);

            if (!taken)
            {
                throw InvitationFaultBuilder.Build(InvitationFailure.InvitationNotFound);
            }

            return invitation;
        }

        private void Answer(PendingInvitation invitation, bool accepted)
        {
            if (accepted)
            {
                StartMatch(invitation);
            }
            else
            {
                NotifyDeclined(invitation);
            }
        }

        private void StartMatch(PendingInvitation invitation)
        {
            EnsureNeitherIsInMatch(invitation);

            CribbageMatch match = _services.MatchRooms.StartMatch(
                invitation.SenderAccountId,
                invitation.RecipientAccountId);

            DiscardPendingInvitations(invitation.SenderAccountId);
            DiscardPendingInvitations(invitation.RecipientAccountId);

            NotifyHost(invitation, match.MatchId);
            NotifyGuest(invitation, match.MatchId);
            SendMatchState(match, invitation.SenderAccountId);
            SendMatchState(match, invitation.RecipientAccountId);
        }

        private void EnsureNeitherIsInMatch(PendingInvitation invitation)
        {
            bool isSenderBusy = _services.MatchRooms.IsInMatch(invitation.SenderAccountId);
            bool isRecipientBusy = _services.MatchRooms.IsInMatch(invitation.RecipientAccountId);

            if (isSenderBusy || isRecipientBusy)
            {
                NotifyDeclined(invitation);
            }

            if (isRecipientBusy)
            {
                throw InvitationFaultBuilder.Build(InvitationFailure.CallerBusy);
            }

            if (isSenderBusy)
            {
                throw InvitationFaultBuilder.Build(InvitationFailure.RecipientBusy);
            }
        }

        private void DiscardPendingInvitations(int accountId)
        {
            IEnumerable<PendingInvitation> pendingInvitations =
                _services.InvitationRegistry.TakeAllFor(accountId);

            foreach (PendingInvitation pending in pendingInvitations)
            {
                if (pending.RecipientAccountId == accountId)
                {
                    NotifyDeclined(pending);
                }
            }
        }

        private void SendMatchState(CribbageMatch match, int accountId)
        {
            MatchState state = _services.StateProjection.BuildMatchState(match, accountId);

            _services.PlayerChannel.TrySendNotification(
                accountId,
                callback => callback.MatchStateChanged(MatchEventType.HandDealt, state));
        }

        private void NotifyHost(PendingInvitation invitation, long matchId)
        {
            MatchStart matchStart = _services.StateProjection.BuildMatchStart(
                matchId,
                invitation.RecipientAccountId,
                true);

            _services.PlayerChannel.TrySendNotification(
                invitation.SenderAccountId,
                callback => callback.MatchStarted(matchStart));
        }

        private void NotifyGuest(PendingInvitation invitation, long matchId)
        {
            MatchStart matchStart = _services.StateProjection.BuildMatchStart(
                matchId,
                invitation.SenderAccountId,
                false);

            _services.PlayerChannel.TrySendNotification(
                invitation.RecipientAccountId,
                callback => callback.MatchStarted(matchStart));
        }

        private void NotifyDeclined(PendingInvitation invitation)
        {
            MatchInvitation declined = BuildInvitation(invitation);

            _services.PlayerChannel.TrySendNotification(
                invitation.SenderAccountId,
                callback => callback.MatchInvitationDeclined(declined));
        }

        private void NotifyWithdrawn(PendingInvitation invitation)
        {
            MatchInvitation withdrawn = BuildInvitation(invitation);

            _services.PlayerChannel.TrySendNotification(
                invitation.RecipientAccountId,
                callback => callback.MatchInvitationDeclined(withdrawn));
        }
    }
}