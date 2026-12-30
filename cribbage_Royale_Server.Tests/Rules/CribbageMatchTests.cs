using System;
using System.Collections.Generic;
using CribbageRoyale.Contracts.DataContracts;
using CribbageRoyale.Rules;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CribbageRoyale.Server.Tests.Rules
{
    [TestClass]
    public class CribbageMatchTests
    {
        private const long MatchId = 1;
        private const int FirstAccountId = 7;
        private const int SecondAccountId = 8;
        private const int CardsPerPlayer = 6;
        private const int CardsAfterDiscard = 4;
        private const int CribSize = 4;
        private const int MaximumCount = 31;
        private const int FaceCardValue = 10;
        private const int WinningScore = 61;
        private const int MaximumActions = 5000;
        private const int FullMatchRepetitions = 20;
        private const int SuitCount = 4;
        private const int PlaysPerHand = 8;

        private static readonly CardRank[] ThirtyOneRanks =
        {
            CardRank.Two, CardRank.Four, CardRank.Nine, CardRank.Six, CardRank.Queen, CardRank.Seven,
            CardRank.Eight, CardRank.Ten, CardRank.King, CardRank.Five, CardRank.Ace, CardRank.Three,
            CardRank.Five
        };

        private static readonly CardRank[] GoRanks =
        {
            CardRank.Two, CardRank.Four, CardRank.Nine, CardRank.Six, CardRank.Queen, CardRank.Seven,
            CardRank.Three, CardRank.Ten, CardRank.King, CardRank.Queen, CardRank.Eight, CardRank.Seven,
            CardRank.Five
        };

        private static readonly CardRank[] HisHeelsRanks =
        {
            CardRank.Two, CardRank.Four, CardRank.Nine, CardRank.Six, CardRank.Queen, CardRank.Seven,
            CardRank.Eight, CardRank.Ten, CardRank.King, CardRank.Five, CardRank.Ace, CardRank.Three,
            CardRank.Jack
        };

        [TestMethod]
        public void AcceptDiscard_CardNotInHand_IsRejected()
        {
            CribbageMatch match = new CribbageMatch(MatchId, FirstAccountId, SecondAccountId);
            List<Card> hand = match.GetHand(FirstAccountId);
            List<Card> discard = new List<Card> { hand[0], BuildCardMissingFrom(hand) };

            bool isAccepted = match.AcceptDiscard(FirstAccountId, discard);

            Assert.IsFalse(isAccepted);
            Assert.AreEqual(CardsPerPlayer, match.GetHand(FirstAccountId).Count);
            Assert.IsFalse(match.HasDiscarded(FirstAccountId));
            Assert.AreEqual(0, match.CribCardCount);
        }

        [TestMethod]
        public void AcceptDiscard_SecondDiscardBySamePlayer_IsRejected()
        {
            CribbageMatch match = new CribbageMatch(MatchId, FirstAccountId, SecondAccountId);
            DiscardFirstTwoCards(match, FirstAccountId);
            List<Card> hand = match.GetHand(FirstAccountId);
            List<Card> secondDiscard = new List<Card> { hand[0], hand[1] };

            bool isAccepted = match.AcceptDiscard(FirstAccountId, secondDiscard);

            Assert.IsFalse(isAccepted);
            Assert.AreEqual(CardsAfterDiscard, match.GetHand(FirstAccountId).Count);
            Assert.AreEqual(2, match.CribCardCount);
        }

        [TestMethod]
        public void AcceptDiscard_BothPlayersDiscard_FillsCribAndRevealsCutCard()
        {
            CribbageMatch match = new CribbageMatch(MatchId, FirstAccountId, SecondAccountId);

            DiscardFirstTwoCards(match, FirstAccountId);
            DiscardFirstTwoCards(match, SecondAccountId);

            Assert.AreEqual(CribSize, match.CribCardCount);
            Assert.IsTrue(match.HasCutCard);
            Assert.AreEqual(MatchPhase.Playing, match.Phase);
        }

        [TestMethod]
        public void AcceptPlay_OutOfTurn_IsRejected()
        {
            CribbageMatch match = BuildMatchInPlay();
            int waitingAccountId = match.GetOpponentId(match.TurnAccountId);
            Card card = match.GetHand(waitingAccountId)[0];

            bool isAccepted = match.AcceptPlay(waitingAccountId, card);

            Assert.IsFalse(isAccepted);
            Assert.AreEqual(0, match.PeggingCount);
            Assert.AreEqual(CardsAfterDiscard, match.GetHand(waitingAccountId).Count);
        }

        [TestMethod]
        public void AcceptPlay_CardNotInHand_IsRejected()
        {
            CribbageMatch match = BuildMatchInPlay();
            int turnAccountId = match.TurnAccountId;
            Card missingCard = BuildCardMissingFrom(match.GetHand(turnAccountId));

            bool isAccepted = match.AcceptPlay(turnAccountId, missingCard);

            Assert.IsFalse(isAccepted);
            Assert.AreEqual(0, match.PeggingCount);
            Assert.AreEqual(turnAccountId, match.TurnAccountId);
        }

        [TestMethod]
        public void AcceptPlay_SameCardTwice_IsRejected()
        {
            CribbageMatch match = BuildMatchInPlay();
            int firstPlayerId = match.TurnAccountId;
            Card repeatedCard = match.GetHand(firstPlayerId)[0];
            match.AcceptPlay(firstPlayerId, repeatedCard);
            int secondPlayerId = match.TurnAccountId;
            match.AcceptPlay(secondPlayerId, match.GetHand(secondPlayerId)[0]);

            bool isAccepted = match.AcceptPlay(firstPlayerId, repeatedCard);

            Assert.AreEqual(firstPlayerId, match.TurnAccountId);
            Assert.IsFalse(isAccepted);
        }

        [TestMethod]
        public void AcceptPlay_FirstPlay_NonDealerStarts()
        {
            CribbageMatch match = BuildMatchInPlay();

            int turnAccountId = match.TurnAccountId;

            Assert.AreEqual(SecondAccountId, turnAccountId);
            Assert.AreEqual(FirstAccountId, match.DealerAccountId);
        }

        [TestMethod]
        public void PlayHand_WithoutWinner_StartsNewHandWithRotatedDealer()
        {
            CribbageMatch match = new CribbageMatch(MatchId, FirstAccountId, SecondAccountId);

            PlayUntilDealerChanges(match);

            Assert.AreEqual(SecondAccountId, match.DealerAccountId);
            Assert.AreEqual(MatchPhase.Discarding, match.Phase);
            Assert.AreEqual(CardsPerPlayer, match.GetHand(FirstAccountId).Count);
            Assert.AreEqual(CardsPerPlayer, match.GetHand(SecondAccountId).Count);
            Assert.AreEqual(0, match.CribCardCount);
            Assert.IsFalse(match.HasCutCard);
        }

        [TestMethod]
        public void PlayMatch_UntilSomeoneReachesSixtyOne_FinishesWithWinner()
        {
            for (int repetition = 0; repetition < FullMatchRepetitions; repetition++)
            {
                CribbageMatch match = new CribbageMatch(MatchId, FirstAccountId, SecondAccountId);

                PlayUntilFinished(match);

                int loserAccountId = match.GetOpponentId(match.WinnerAccountId);
                Assert.AreEqual(MatchPhase.Finished, match.Phase);
                Assert.IsTrue(match.IsParticipant(match.WinnerAccountId));
                Assert.AreEqual(WinningScore, match.GetScore(match.WinnerAccountId));
                Assert.IsTrue(match.GetScore(loserAccountId) < WinningScore);
            }
        }

        [TestMethod]
        public void Cancel_MatchInProgress_FinishesWithoutWinner()
        {
            CribbageMatch match = new CribbageMatch(MatchId, FirstAccountId, SecondAccountId);

            bool isCancelled = match.Cancel();

            Assert.IsTrue(isCancelled);
            Assert.AreEqual(0, match.WinnerAccountId);
            Assert.AreEqual(MatchPhase.Finished, match.Phase);
        }

        [TestMethod]
        public void Cancel_FinishedMatch_KeepsWinner()
        {
            CribbageMatch match = BuildMatchInPlay(HisHeelsRanks, 59, 0);

            bool isCancelled = match.Cancel();

            Assert.IsFalse(isCancelled);
            Assert.AreEqual(FirstAccountId, match.WinnerAccountId);
        }

        [TestMethod]
        public void AcceptDiscard_CancelledMatch_IsRejected()
        {
            CribbageMatch match = new CribbageMatch(MatchId, FirstAccountId, SecondAccountId);
            match.Cancel();

            bool isAccepted = DiscardFirstTwoCards(match, FirstAccountId);

            Assert.IsFalse(isAccepted);
        }

        [TestMethod]
        public void CountHands_BothPlayersReachSixtyOne_NonDealerWins()
        {
            CribbageMatch match = BuildMatchInPlay(ThirtyOneRanks, 59, 58);

            PlayCards(match, PlaysPerHand);

            Assert.AreEqual(MatchPhase.Finished, match.Phase);
            Assert.AreEqual(SecondAccountId, match.WinnerAccountId);
            Assert.AreEqual(WinningScore, match.GetScore(SecondAccountId));
            Assert.AreEqual(60, match.GetScore(FirstAccountId));
        }

        [TestMethod]
        public void AcceptPlay_LastCardReachesSixtyOne_WinsBeforeHandsAreCounted()
        {
            CribbageMatch match = BuildMatchInPlay(ThirtyOneRanks, 60, 58);

            PlayCards(match, PlaysPerHand);

            Assert.AreEqual(MatchPhase.Finished, match.Phase);
            Assert.AreEqual(FirstAccountId, match.WinnerAccountId);
            Assert.AreEqual(WinningScore, match.GetScore(FirstAccountId));
            Assert.AreEqual(60, match.GetScore(SecondAccountId));
        }

        [TestMethod]
        public void AcceptDiscard_CutCardIsJack_DealerScores2()
        {
            CribbageMatch match = BuildMatchInPlay(HisHeelsRanks, 0, 0);

            Assert.AreEqual(2, match.GetScore(FirstAccountId));
            Assert.AreEqual(0, match.GetScore(SecondAccountId));
            Assert.AreEqual(MatchPhase.Playing, match.Phase);
        }

        [TestMethod]
        public void AcceptDiscard_HisHeelsReachesSixtyOne_DealerWins()
        {
            CribbageMatch match = BuildMatchInPlay(HisHeelsRanks, 59, 60);

            Assert.AreEqual(MatchPhase.Finished, match.Phase);
            Assert.AreEqual(FirstAccountId, match.WinnerAccountId);
        }

        [TestMethod]
        public void AcceptPlay_NobodyCanContinue_LastPlayerScoresGo()
        {
            CribbageMatch match = BuildMatchInPlay(GoRanks, 0, 0);

            PlayCards(match, 3);

            Assert.AreEqual(1, match.GetScore(SecondAccountId));
            Assert.AreEqual(0, match.GetScore(FirstAccountId));
            Assert.AreEqual(0, match.PeggingCount);
            Assert.AreEqual(FirstAccountId, match.TurnAccountId);
        }

        [TestMethod]
        public void AcceptPlay_CardExceedsThirtyOne_IsRejected()
        {
            CribbageMatch match = BuildMatchInPlay(ThirtyOneRanks, 0, 0);
            PlayCards(match, 3);
            Card queen = match.GetHand(FirstAccountId)[1];

            bool isAccepted = match.AcceptPlay(FirstAccountId, queen);

            Assert.IsFalse(isAccepted);
            Assert.AreEqual(24, match.PeggingCount);
            Assert.AreEqual(FirstAccountId, match.TurnAccountId);
            Assert.AreEqual(3, match.GetHand(FirstAccountId).Count);
        }

        [TestMethod]
        public void AcceptPlay_CountReachesThirtyOne_Scores2AndRestartsCount()
        {
            CribbageMatch match = BuildMatchInPlay(ThirtyOneRanks, 0, 0);

            PlayCards(match, 5);

            Assert.AreEqual(2, match.GetScore(SecondAccountId));
            Assert.AreEqual(0, match.PeggingCount);
            Assert.AreEqual(0, match.GetPlayedCards().Count);
            Assert.AreEqual(FirstAccountId, match.TurnAccountId);
        }

        private static CribbageMatch BuildMatchInPlay(CardRank[] ranks, int firstScore, int secondScore)
        {
            CribbageMatch match = new CribbageMatch(MatchId, FirstAccountId, SecondAccountId);
            match.StartFrom(BuildDeck(ranks), firstScore, secondScore);
            DiscardFirstTwoCards(match, FirstAccountId);
            DiscardFirstTwoCards(match, SecondAccountId);

            return match;
        }

        private static Deck BuildDeck(CardRank[] ranks)
        {
            List<Card> cards = new List<Card>();

            for (int position = 0; position < ranks.Length; position++)
            {
                cards.Add(new Card { Rank = ranks[position], Suit = (CardSuit)(position % SuitCount) });
            }

            return new Deck(cards);
        }

        private static void PlayCards(CribbageMatch match, int count)
        {
            for (int play = 0; play < count; play++)
            {
                PlayFirstPlayableCard(match);
            }
        }

        private static CribbageMatch BuildMatchInPlay()
        {
            CribbageMatch match = new CribbageMatch(MatchId, FirstAccountId, SecondAccountId);
            DiscardFirstTwoCards(match, FirstAccountId);
            DiscardFirstTwoCards(match, SecondAccountId);

            return match;
        }

        private static void PlayUntilDealerChanges(CribbageMatch match)
        {
            int startingDealerId = match.DealerAccountId;

            for (int action = 0; action < MaximumActions && match.DealerAccountId == startingDealerId; action++)
            {
                PlayNextAction(match);
            }
        }

        private static void PlayUntilFinished(CribbageMatch match)
        {
            for (int action = 0; action < MaximumActions && match.Phase != MatchPhase.Finished; action++)
            {
                PlayNextAction(match);
            }
        }

        private static void PlayNextAction(CribbageMatch match)
        {
            if (match.Phase == MatchPhase.Discarding)
            {
                DiscardPendingPlayers(match);
            }
            else if (match.Phase == MatchPhase.Playing)
            {
                PlayFirstPlayableCard(match);
            }
        }

        private static void DiscardPendingPlayers(CribbageMatch match)
        {
            if (!match.HasDiscarded(FirstAccountId))
            {
                Assert.IsTrue(DiscardFirstTwoCards(match, FirstAccountId));
            }

            if (!match.HasDiscarded(SecondAccountId))
            {
                Assert.IsTrue(DiscardFirstTwoCards(match, SecondAccountId));
            }
        }

        private static void PlayFirstPlayableCard(CribbageMatch match)
        {
            int turnAccountId = match.TurnAccountId;
            List<Card> playableCards = new List<Card>();

            foreach (Card card in match.GetHand(turnAccountId))
            {
                if (match.PeggingCount + GetCardValue(card) <= MaximumCount)
                {
                    playableCards.Add(card);
                }
            }

            Assert.AreNotEqual(0, playableCards.Count, "The player in turn has no playable card.");
            Assert.IsTrue(match.AcceptPlay(turnAccountId, playableCards[0]));
            Assert.IsTrue(match.PeggingCount <= MaximumCount);
        }

        private static int GetCardValue(Card card)
        {
            return Math.Min((int)card.Rank, FaceCardValue);
        }

        private static bool DiscardFirstTwoCards(CribbageMatch match, int accountId)
        {
            List<Card> hand = match.GetHand(accountId);
            List<Card> discard = new List<Card> { hand[0], hand[1] };

            return match.AcceptDiscard(accountId, discard);
        }

        private static Card BuildCardMissingFrom(List<Card> hand)
        {
            List<Card> missingCards = new List<Card>();

            foreach (Card card in BuildAllCards())
            {
                if (!ContainsCard(hand, card))
                {
                    missingCards.Add(card);
                }
            }

            return missingCards[0];
        }

        private static List<Card> BuildAllCards()
        {
            List<Card> cards = new List<Card>();

            foreach (CardSuit suit in Enum.GetValues(typeof(CardSuit)))
            {
                foreach (CardRank rank in Enum.GetValues(typeof(CardRank)))
                {
                    cards.Add(new Card { Rank = rank, Suit = suit });
                }
            }

            return cards;
        }

        private static bool ContainsCard(List<Card> cards, Card wanted)
        {
            bool isContained = false;

            foreach (Card card in cards)
            {
                if (card.Rank == wanted.Rank && card.Suit == wanted.Suit)
                {
                    isContained = true;
                }
            }

            return isContained;
        }
    }
}
