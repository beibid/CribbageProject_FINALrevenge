using System;
using System.ServiceModel;
using cribbage_Royale_DataAccess.DataAccess;
using CribbageRoyale.Contracts.DataContracts;
using CribbageRoyale.Contracts.FaultContracts;
using CribbageRoyale.Contracts.ServiceContracts;
using CribbageRoyale.Server.Connections;
using CribbageRoyale.Server.Matches;
using CribbageRoyale.Server.Projection;
using CribbageRoyale.Server.Services;
using CribbageRoyale.Server.Sessions;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace CribbageRoyale.Server.Tests.Services
{
    [TestClass]
    public class MatchInvitationServiceTests
    {
        private const int CallerAccountId = 7;
        private const int FriendAccountId = 8;
        private const int OtherAccountId = 9;

        private Mock<IFriendshipRepository> _friendshipRepositoryMock;
        private Mock<IPlayerChannel> _playerChannelMock;
        private MatchInvitationRegistry _invitationRegistry;
        private MatchRoomRegistry _matchRooms;
        private MatchInvitationService _service;

        [TestInitialize]
        public void SetUp()
        {
            _friendshipRepositoryMock = new Mock<IFriendshipRepository>();
            _playerChannelMock = new Mock<IPlayerChannel>();
            _invitationRegistry = new MatchInvitationRegistry();
            _matchRooms = new MatchRoomRegistry();
            _friendshipRepositoryMock
                .Setup(repository => repository.AreFriends(CallerAccountId, FriendAccountId))
                .Returns(true);

            MatchInvitationServices services = new MatchInvitationServices();
            services.CallerSession = BuildCallerSession();
            services.FriendshipRepository = _friendshipRepositoryMock.Object;
            services.PlayerChannel = _playerChannelMock.Object;
            services.StateProjection = BuildStateProjection();
            services.InvitationRegistry = _invitationRegistry;
            services.MatchRooms = _matchRooms;

            _service = new MatchInvitationService(services, new Mock<ILogger>().Object);
        }

        [TestMethod]
        public void SendInvitation_OwnAccount_RejectsWithCannotInviteSelf()
        {
            VerifyRejection(CallerAccountId, InvitationFailure.CannotInviteSelf);
        }

        [TestMethod]
        public void SendInvitation_NotFriends_RejectsWithFriendshipNotFound()
        {
            VerifyRejection(OtherAccountId, InvitationFailure.FriendshipNotFound);
        }

        [TestMethod]
        public void SendInvitation_CallerInMatch_RejectsWithCallerBusy()
        {
            _matchRooms.StartMatch(CallerAccountId, OtherAccountId);

            VerifyRejection(FriendAccountId, InvitationFailure.CallerBusy);
        }

        [TestMethod]
        public void SendInvitation_RecipientNotConnected_RejectsAndDiscardsInvitation()
        {
            VerifyRejection(FriendAccountId, InvitationFailure.RecipientUnavailable);

            Assert.AreEqual(0, _invitationRegistry.TakeAllFor(FriendAccountId).Count);
        }

        [TestMethod]
        public void RespondToInvitation_Accepted_StartsMatchForBothPlayers()
        {
            long invitationId = CreateReceivedInvitation();

            _service.RespondToInvitation(invitationId, true);

            Assert.IsTrue(_matchRooms.IsInMatch(CallerAccountId));
            Assert.IsTrue(_matchRooms.IsInMatch(FriendAccountId));
        }

        [TestMethod]
        public void RespondToInvitation_Declined_NotifiesSenderWithoutStartingMatch()
        {
            long invitationId = CreateReceivedInvitation();

            _service.RespondToInvitation(invitationId, false);

            _playerChannelMock.Verify(
                channel => channel.TrySendNotification(FriendAccountId, It.IsAny<Action<IGameClientCallback>>()),
                Times.Once);
            Assert.IsFalse(_matchRooms.IsInMatch(CallerAccountId));
            Assert.IsFalse(_matchRooms.IsInMatch(FriendAccountId));
        }

        private long CreateReceivedInvitation()
        {
            PendingInvitation invitation;
            _invitationRegistry.TryCreate(FriendAccountId, CallerAccountId, out invitation);

            return invitation.InvitationId;
        }

        private void VerifyRejection(int recipientAccountId, InvitationFailure expectedFailure)
        {
            FaultException<InvitationFault> faultException =
                Assert.ThrowsException<FaultException<InvitationFault>>(
                    () => _service.SendInvitation(recipientAccountId));

            Assert.AreEqual(expectedFailure, faultException.Detail.Reason);
        }

        private static CallerSession BuildCallerSession()
        {
            Mock<CallerSession> callerSessionMock =
                new Mock<CallerSession>(new Mock<ISessionTokens>().Object);
            callerSessionMock
                .Setup(callerSession => callerSession.RequireRegisteredAccount())
                .Returns(new SessionIdentity(CallerAccountId, false));

            return callerSessionMock.Object;
        }

        private static IStateProjection BuildStateProjection()
        {
            Mock<IStateProjection> stateProjectionMock = new Mock<IStateProjection>();
            stateProjectionMock
                .Setup(projection => projection.BuildMatchInvitation(
                    It.IsAny<long>(), It.IsAny<int>(), It.IsAny<int>()))
                .Returns<long, int, int>(
                    (invitationId, senderAccountId, recipientAccountId) =>
                        new MatchInvitation { InvitationId = invitationId });

            return stateProjectionMock.Object;
        }
    }
}
