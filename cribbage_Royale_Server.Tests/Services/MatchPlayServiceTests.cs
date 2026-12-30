using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using CribbageRoyale.Contracts.DataContracts;
using CribbageRoyale.Contracts.FaultContracts;
using CribbageRoyale.Contracts.ServiceContracts;
using CribbageRoyale.Rules;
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
    public class MatchPlayServiceTests
    {
        private const int DealerAccountId = 7;
        private const int RivalAccountId = 8;
        private const int OutsiderAccountId = 9;
        private const int CardsInUse = 13;
        private const long UnknownMatchId = 99;

        private Mock<CallerSession> _callerSessionMock;
        private Mock<IPlayerChannel> _playerChannelMock;
        private MatchRoomRegistry _matchRooms;
        private CribbageMatch _match;
        private MatchPlayService _service;

        [TestInitialize]
        public void SetUp()
        {
            _callerSessionMock = new Mock<CallerSession>(new Mock<ISessionTokens>().Object);
            _playerChannelMock = new Mock<IPlayerChannel>();
            _matchRooms = new MatchRoomRegistry();
            _match = _matchRooms.StartMatch(DealerAccountId, RivalAccountId);

            MatchPlayServices services = new MatchPlayServices();
            services.CallerSession = _callerSessionMock.Object;
            services.PlayerChannel = _playerChannelMock.Object;
            services.StateProjection = new Mock<IStateProjection>().Object;
            services.MatchRooms = _matchRooms;

            _service = new MatchPlayService(services, new Mock<ILogger>().Object);
            SetCaller(DealerAccountId);
        }

        [TestMethod]
        public void DiscardToCrib_HisHeelsWinsMatch_NotifiesBothAndClosesMatch()
        {
            _match.StartFrom(BuildDeckOf(CardRank.Jack), 59, 0);
            _match.AcceptDiscard(RivalAccountId, TakeTwoCards(RivalAccountId));

            _service.DiscardToCrib(BuildDiscard(_match.MatchId, TakeTwoCards(DealerAccountId)));

            Assert.AreEqual(DealerAccountId, _match.WinnerAccountId);
            VerifyNotificationSentTo(DealerAccountId);
            VerifyNotificationSentTo(RivalAccountId);
            VerifyMatchIsClosed();
        }

        [TestMethod]
        public void PlayCard_WinningPlay_NotifiesBothAndClosesMatch()
        {
            _match.StartFrom(BuildDeckOf(CardRank.Ten), 60, 0);
            DiscardBoth();
            _match.AcceptPlay(RivalAccountId, _match.GetHand(RivalAccountId)[0]);

            _service.PlayCard(BuildPlay(_match.GetHand(DealerAccountId)[0]));

            Assert.AreEqual(DealerAccountId, _match.WinnerAccountId);
            VerifyNotificationSentTo(DealerAccountId);
            VerifyNotificationSentTo(RivalAccountId);
            VerifyMatchIsClosed();
        }

        [TestMethod]
        public void AbandonMatch_MatchInProgress_CancelsMatchAndNotifiesRival()
        {
            _service.AbandonMatch(_match.MatchId);

            Assert.AreEqual(0, _match.WinnerAccountId);
            VerifyNotificationSentTo(RivalAccountId);
            VerifyMatchIsClosed();
        }

        [TestMethod]
        public void DiscardToCrib_UnknownMatch_RejectsWithMatchNotFound()
        {
            CribDiscard discard = BuildDiscard(UnknownMatchId, TakeTwoCards(DealerAccountId));

            VerifyRejection(() => _service.DiscardToCrib(discard), MatchFailure.MatchNotFound);
        }

        [TestMethod]
        public void DiscardToCrib_CallerOutsideMatch_RejectsWithNotAParticipant()
        {
            SetCaller(OutsiderAccountId);
            CribDiscard discard = BuildDiscard(_match.MatchId, TakeTwoCards(DealerAccountId));

            VerifyRejection(() => _service.DiscardToCrib(discard), MatchFailure.NotAParticipant);
        }

        [TestMethod]
        public void DiscardToCrib_RivalCards_RejectsWithInvalidDiscard()
        {
            CribDiscard discard = BuildDiscard(_match.MatchId, TakeTwoCards(RivalAccountId));

            VerifyRejection(() => _service.DiscardToCrib(discard), MatchFailure.InvalidDiscard);
        }

        [TestMethod]
        public void PlayCard_WhileDiscarding_RejectsWithMatchNotInProgress()
        {
            CardPlay play = BuildPlay(_match.GetHand(DealerAccountId)[0]);

            VerifyRejection(() => _service.PlayCard(play), MatchFailure.MatchNotInProgress);
        }

        [TestMethod]
        public void PlayCard_OutOfTurn_RejectsWithNotYourTurn()
        {
            _match.StartFrom(BuildDeckOf(CardRank.Ten), 0, 0);
            DiscardBoth();
            CardPlay play = BuildPlay(_match.GetHand(DealerAccountId)[0]);

            VerifyRejection(() => _service.PlayCard(play), MatchFailure.NotYourTurn);
        }

        [TestMethod]
        public void PlayCard_CardNotInHand_RejectsWithInvalidPlay()
        {
            _match.StartFrom(BuildDeckOf(CardRank.Ten), 0, 0);
            DiscardBoth();
            SetCaller(RivalAccountId);
            CardPlay play = BuildPlay(new Card { Rank = CardRank.Ace, Suit = CardSuit.Hearts });

            VerifyRejection(() => _service.PlayCard(play), MatchFailure.InvalidPlay);
        }

        private void SetCaller(int accountId)
        {
            _callerSessionMock
                .Setup(callerSession => callerSession.RequireRegisteredAccount())
                .Returns(new SessionIdentity(accountId, false));
        }

        private void DiscardBoth()
        {
            _match.AcceptDiscard(DealerAccountId, TakeTwoCards(DealerAccountId));
            _match.AcceptDiscard(RivalAccountId, TakeTwoCards(RivalAccountId));
        }

        private List<Card> TakeTwoCards(int accountId)
        {
            return _match.GetHand(accountId).Take(2).ToList();
        }

        private CardPlay BuildPlay(Card card)
        {
            return new CardPlay { MatchId = _match.MatchId, Card = card };
        }

        private void VerifyMatchIsClosed()
        {
            Assert.AreEqual(MatchPhase.Finished, _match.Phase);
            Assert.IsFalse(_matchRooms.IsInMatch(DealerAccountId));
            Assert.IsFalse(_matchRooms.IsInMatch(RivalAccountId));
        }

        private void VerifyNotificationSentTo(int accountId)
        {
            _playerChannelMock.Verify(
                channel => channel.TrySendNotification(accountId, It.IsAny<Action<IGameClientCallback>>()),
                Times.Once);
        }

        private static void VerifyRejection(Action operation, MatchFailure expectedFailure)
        {
            FaultException<MatchFault> faultException =
                Assert.ThrowsException<FaultException<MatchFault>>(operation);

            Assert.AreEqual(expectedFailure, faultException.Detail.Reason);
        }

        private static CribDiscard BuildDiscard(long matchId, List<Card> cards)
        {
            return new CribDiscard { MatchId = matchId, Cards = cards };
        }

        private static Deck BuildDeckOf(CardRank rank)
        {
            Card card = new Card { Rank = rank, Suit = CardSuit.Spades };

            return new Deck(Enumerable.Repeat(card, CardsInUse).ToList());
        }
    }
}
