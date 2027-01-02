using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using CribbageRoyale.Contracts.DataContracts;
using cribbage_Royale_PROYECTO.Localization;
using cribbage_Royale_PROYECTO.Models;
using cribbage_Royale_PROYECTO.Properties.Langs;
using cribbage_Royale_PROYECTO.ServiceAccess;
using cribbage_Royale_PROYECTO.Session;
using cribbage_Royale_PROYECTO.Views.Dialogs;

namespace cribbage_Royale_PROYECTO.Views
{
    public partial class GamePage : Page
    {
        private const int WinningScore = 61;
        private const int CardsToDiscard = 2;
        private const int HandSize = 6;
        private const int MaximumCount = 31;
        private const int FaceCardValue = 10;

        private readonly MatchStart _matchStart;
        private readonly GameClientCallback _sessionCallback;
        private readonly MatchPlayClient _matchPlayClient;

        private List<PlayingCardItem> _playerHand;
        private List<Card> _ownCards;
        private MatchPhase _phase;
        private bool _isOwnTurn;
        private bool _isWinner;
        private bool _hasWinner;
        private int _peggingCount;
        private int _stateVersion;
        private bool _isShowingRules;

        public GamePage(MatchStart matchStart)
        {
            InitializeComponent();
            _matchStart = matchStart;
            _playerHand = new List<PlayingCardItem>();
            _ownCards = new List<Card>();
            _phase = MatchPhase.Discarding;
            _isOwnTurn = false;
            _isWinner = false;
            _hasWinner = false;
            _peggingCount = 0;
            _isShowingRules = false;
            _sessionCallback = ((App)Application.Current).SessionCallback;
            _matchPlayClient = ((App)Application.Current).MatchPlayClient;
            _sessionCallback.MatchStateReceived += SessionCallback_MatchStateReceived;
            _sessionCallback.PresenceReceived += SessionCallback_PresenceReceived;
            Loaded += GamePage_Loaded;
            Unloaded += GamePage_Unloaded;
            ShowMatchHeader();
            ShowEmptyTable();
        }

        private void SessionCallback_MatchStateReceived(object sender, MatchStateChangedEventArgs e)
        {
            if (e.State.MatchId == _matchStart.MatchId)
            {
                ShowState(e.State);
                ShowMatchNotice(e.EventType);

                if (e.State.Phase == MatchPhase.Finished)
                {
                    StopListening();
                }
            }
        }

        private void SessionCallback_PresenceReceived(object sender, PresenceChangedEventArgs e)
        {
            if (e.Presence.Account.AccountId == _matchStart.Opponent.AccountId)
            {
                ShowRivalPresence(e.Presence.IsConnected);
            }
        }

        private void GamePage_Loaded(object sender, RoutedEventArgs e)
        {
            _isShowingRules = false;
        }

        private void GamePage_Unloaded(object sender, RoutedEventArgs e)
        {
            if (!_isShowingRules)
            {
                StopListening();
            }
        }

        private void StopListening()
        {
            _sessionCallback.MatchStateReceived -= SessionCallback_MatchStateReceived;
            _sessionCallback.PresenceReceived -= SessionCallback_PresenceReceived;
            Loaded -= GamePage_Loaded;
            Unloaded -= GamePage_Unloaded;
        }

        private void ShowMatchHeader()
        {
            opponentNameTextBlock.Text = string.Format(
                CultureInfo.CurrentCulture,
                Lang.Game_OpponentFormat,
                ResolveOpponentName());

            hostBadgeBorder.Visibility = ResolveVisibility(_matchStart.IsHost);
            ShowRivalPresence(true);

            goalTextBlock.Text = string.Format(
                CultureInfo.CurrentCulture,
                Lang.Game_GoalFormat,
                WinningScore);

            timeRemainingTextBlock.Text = string.Empty;
            lastGainTextBlock.Text = string.Empty;
        }

        private void ShowEmptyTable()
        {
            opponentHandItemsControl.ItemsSource = BuildFaceDownHand(HandSize);
            playerHandItemsControl.ItemsSource = _playerHand;
            playedCardsItemsControl.ItemsSource = new List<PlayingCardItem>();
            opponentTrackItemsControl.ItemsSource = BuildTrack(0);
            playerTrackItemsControl.ItemsSource = BuildTrack(0);
            ShowHandAvailability();
            ShowCrib(0);
            ShowCutCard(null);
            ShowScore(0, 0);
            ShowRunningCount(0);
            ShowTurn();
            ShowPhase(MatchPhase.Discarding);
        }

        private void ShowState(MatchState state)
        {
            _stateVersion = state.StateVersion;
            _phase = state.Phase;
            _peggingCount = state.PeggingCount;
            _isOwnTurn = state.TurnAccountId != state.Rival.AccountId;
            _isWinner = IsOwnVictory(state);
            _hasWinner = state.WinnerAccountId != 0;
            _ownCards = ResolveOwnCards(state);
            _playerHand = BuildCards(_ownCards);
            ShowHandAvailability();
            playerHandItemsControl.ItemsSource = _playerHand;
            opponentHandItemsControl.ItemsSource = BuildFaceDownHand(state.RivalCardCount);
            playedCardsItemsControl.ItemsSource = BuildCards(state.PlayedCards);
            opponentTrackItemsControl.ItemsSource = BuildTrack(state.RivalScore);
            playerTrackItemsControl.ItemsSource = BuildTrack(state.OwnScore);
            ShowCrib(state.CribCardCount);
            ShowCribOwner(state);
            ShowCutCard(state.CutCard);
            ShowScore(state.OwnScore, state.RivalScore);
            ShowRunningCount(state.PeggingCount);
            ShowTurn();
            ShowPhase(state.Phase);
        }

        private void ShowRivalPresence(bool isConnected)
        {
            rivalOnlinePanel.Visibility = ResolveVisibility(isConnected);
            rivalOfflinePanel.Visibility = ResolveVisibility(!isConnected);
        }

        private void ShowMatchNotice(MatchEventType eventType)
        {
            if (eventType == MatchEventType.RivalDisconnected)
            {
                ShowRivalPresence(false);
                matchMessagePanel.ShowError(Lang.Game_RivalDisconnectedMessage);
            }
            else if (eventType == MatchEventType.Resumed)
            {
                ShowRivalPresence(true);
                matchMessagePanel.HidePanel();
            }
            else if (eventType == MatchEventType.MatchCancelled)
            {
                matchMessagePanel.ShowError(Lang.Game_MatchCancelledMessage);
            }
        }

        private void ShowCribOwner(MatchState state)
        {
            cribOwnerTextBlock.Text = Lang.Game_CribOwnerOpponent;

            if (state.DealerAccountId != state.Rival.AccountId)
            {
                cribOwnerTextBlock.Text = Lang.Game_CribOwnerYou;
            }
        }

        private void ShowTurn()
        {
            turnTextBlock.Text = Lang.Game_RivalTurn;

            if (_phase == MatchPhase.Finished)
            {
                turnTextBlock.Text = ResolveOutcomeText();
            }
            else if (_isOwnTurn)
            {
                turnTextBlock.Text = Lang.Game_YourTurn;
            }
        }

        private string ResolveOutcomeText()
        {
            string text = Lang.Game_YouLost;

            if (_isWinner)
            {
                text = Lang.Game_YouWon;
            }
            else if (!_hasWinner)
            {
                text = Lang.Game_MatchCancelled;
            }

            return text;
        }

        private void ShowHandAvailability()
        {
            bool isHandEnabled = ResolveHandEnabled();

            discardButton.IsEnabled = isHandEnabled;

            for (int index = 0; index < _playerHand.Count; index++)
            {
                _playerHand[index].IsPlayable = isHandEnabled && IsCardAllowed(_ownCards[index]);
            }
        }

        private bool ResolveHandEnabled()
        {
            bool isEnabled = _playerHand.Count == HandSize;

            if (_phase == MatchPhase.Playing)
            {
                isEnabled = _isOwnTurn;
            }
            else if (_phase == MatchPhase.Finished)
            {
                isEnabled = false;
            }

            return isEnabled;
        }

        private bool IsCardAllowed(Card card)
        {
            bool isAllowed = true;

            if (_phase == MatchPhase.Playing)
            {
                isAllowed = _peggingCount + GetCardValue(card.Rank) <= MaximumCount;
            }

            return isAllowed;
        }

        private void ShowCrib(int cardCount)
        {
            cribItemsControl.ItemsSource = BuildFaceDownHand(cardCount);
            cribEmptyTextBlock.Visibility = ResolveVisibility(cardCount == 0);
        }

        private void ShowPhase(MatchPhase phase)
        {
            bool isDiscardPhase = phase == MatchPhase.Discarding;

            discardPanel.Visibility = ResolveVisibility(isDiscardPhase);
            playPanel.Visibility = ResolveVisibility(!isDiscardPhase);
            discardButton.Visibility = ResolveVisibility(isDiscardPhase);
            leaveMatchButton.Content = ResolveLeaveButtonText(phase);

            if (isDiscardPhase)
            {
                ShowDiscardTexts();
            }
            else
            {
                ShowPlayTexts();
            }
        }

        private void ShowDiscardTexts()
        {
            phaseTitleTextBlock.Text = Lang.Game_PhaseDiscardTitle;
            phaseFirstLineTextBlock.Text = Lang.Game_PhaseDiscardText1;
            phaseSecondLineTextBlock.Text = Lang.Game_PhaseDiscardText2;
        }

        private void ShowPlayTexts()
        {
            phaseTitleTextBlock.Text = Lang.Game_PhasePlayTitle;
            phaseFirstLineTextBlock.Text = Lang.Game_PhasePlayText1;
            phaseSecondLineTextBlock.Text = Lang.Game_PhasePlayText2;
        }

        private void ShowCutCard(Card card)
        {
            PlayingCardItem item = new PlayingCardItem();

            if (card != null)
            {
                item = BuildCard(card);
            }

            starterCardContentControl.Content = item;
        }

        private void ShowScore(int ownScore, int rivalScore)
        {
            scoreTextBlock.Text = string.Format(
                CultureInfo.CurrentCulture,
                Lang.Game_ScoreFormat,
                ownScore,
                rivalScore,
                WinningScore);
        }

        private void ShowRunningCount(int peggingCount)
        {
            runningCountTextBlock.Text = string.Format(
                CultureInfo.CurrentCulture,
                Lang.Game_RunningCountFormat,
                peggingCount);
        }

        private string ResolveOpponentName()
        {
            string name = Lang.Game_OpponentUnknown;

            if (!string.IsNullOrWhiteSpace(_matchStart.Opponent.DisplayName))
            {
                name = _matchStart.Opponent.DisplayName;
            }

            return name;
        }

        private List<Card> GetSelectedCards()
        {
            List<Card> selected = new List<Card>();

            for (int index = 0; index < _playerHand.Count; index++)
            {
                if (_playerHand[index].IsSelected)
                {
                    selected.Add(_ownCards[index]);
                }
            }

            return selected;
        }

        private Card ResolveCardOf(PlayingCardItem item)
        {
            Card card = null;
            int position = _playerHand.IndexOf(item);

            if (position >= 0)
            {
                card = _ownCards[position];
            }

            return card;
        }

        private CribDiscard BuildDiscard(List<Card> cards)
        {
            CribDiscard discard = new CribDiscard();
            discard.MatchId = _matchStart.MatchId;
            discard.Cards = cards;
            discard.ExpectedStateVersion = _stateVersion;

            return discard;
        }

        private CardPlay BuildPlay(Card card)
        {
            CardPlay play = new CardPlay();
            play.MatchId = _matchStart.MatchId;
            play.Card = card;
            play.ExpectedStateVersion = _stateVersion;

            return play;
        }

        private async Task SendDiscardAsync(List<Card> cards)
        {
            discardButton.IsEnabled = false;

            MatchActionResult result = await _matchPlayClient.DiscardAsync(
                CurrentSession.SessionToken,
                BuildDiscard(cards));

            if (!result.Succeeded)
            {
                discardButton.IsEnabled = true;
                matchMessagePanel.ShowError(ServiceFailureMessages.Resolve(result.Reason));
            }
        }

        private async Task SendPlayAsync(Card card)
        {
            MatchActionResult result = await _matchPlayClient.PlayCardAsync(
                CurrentSession.SessionToken,
                BuildPlay(card));

            if (!result.Succeeded)
            {
                matchMessagePanel.ShowError(ServiceFailureMessages.Resolve(result.Reason));
            }
        }

        private async Task AbandonAndLeaveAsync()
        {
            bool isConfirmed = MessageDialog.ShowConfirmation(
                Window.GetWindow(this),
                Lang.Game_LeaveConfirmationMessage);

            if (isConfirmed)
            {
                leaveMatchButton.IsEnabled = false;

                await _matchPlayClient.AbandonAsync(
                    CurrentSession.SessionToken,
                    _matchStart.MatchId);

                if (NavigationService != null)
                {
                    NavigationService.Navigate(new Lobby());
                }
            }
        }

        private static string ResolveLeaveButtonText(MatchPhase phase)
        {
            string text = Lang.Game_LeaveButton;

            if (phase == MatchPhase.Finished)
            {
                text = Lang.Game_BackToLobbyButton;
            }

            return text;
        }

        private static int GetCardValue(CardRank rank)
        {
            int value = (int)rank;

            if (value > FaceCardValue)
            {
                value = FaceCardValue;
            }

            return value;
        }

        private static bool IsOwnVictory(MatchState state)
        {
            return state.WinnerAccountId != 0
                && state.WinnerAccountId != state.Rival.AccountId;
        }

        private static List<Card> ResolveOwnCards(MatchState state)
        {
            List<Card> cards = new List<Card>();

            if (state.OwnHand != null)
            {
                cards.AddRange(state.OwnHand);
            }

            return cards;
        }

        private static Visibility ResolveVisibility(bool isVisible)
        {
            Visibility visibility = Visibility.Collapsed;

            if (isVisible)
            {
                visibility = Visibility.Visible;
            }

            return visibility;
        }

        private static List<PlayingCardItem> BuildCards(List<Card> cards)
        {
            List<PlayingCardItem> items = new List<PlayingCardItem>();

            if (cards != null)
            {
                foreach (Card card in cards)
                {
                    items.Add(BuildCard(card));
                }
            }

            return items;
        }

        private static PlayingCardItem BuildCard(Card card)
        {
            PlayingCardItem item = new PlayingCardItem();
            item.Rank = ResolveRank(card.Rank);
            item.Suit = ResolveSuit(card.Suit);
            item.IsRedSuit = IsRedSuit(card.Suit);

            return item;
        }

        private static List<PlayingCardItem> BuildFaceDownHand(int count)
        {
            List<PlayingCardItem> cards = new List<PlayingCardItem>();

            for (int index = 0; index < count; index++)
            {
                cards.Add(new PlayingCardItem());
            }

            return cards;
        }

        private static List<BoardHoleItem> BuildTrack(int score)
        {
            List<BoardHoleItem> holes = new List<BoardHoleItem>();

            for (int position = 1; position <= WinningScore; position++)
            {
                BoardHoleItem hole = new BoardHoleItem();
                hole.Position = position;
                hole.HasPeg = position == score;
                holes.Add(hole);
            }

            return holes;
        }

        private static string ResolveRank(CardRank rank)
        {
            string text;

            switch (rank)
            {
                case CardRank.Ace:
                    text = "A";
                    break;
                case CardRank.Jack:
                    text = "J";
                    break;
                case CardRank.Queen:
                    text = "Q";
                    break;
                case CardRank.King:
                    text = "K";
                    break;
                default:
                    text = ((int)rank).ToString(CultureInfo.InvariantCulture);
                    break;
            }

            return text;
        }

        private static string ResolveSuit(CardSuit suit)
        {
            string symbol;

            switch (suit)
            {
                case CardSuit.Hearts:
                    symbol = "\u2665";
                    break;
                case CardSuit.Diamonds:
                    symbol = "\u2666";
                    break;
                case CardSuit.Clubs:
                    symbol = "\u2663";
                    break;
                case CardSuit.Spades:
                    symbol = "\u2660";
                    break;
                default:
                    symbol = string.Empty;
                    break;
            }

            return symbol;
        }

        private static bool IsRedSuit(CardSuit suit)
        {
            return suit == CardSuit.Hearts || suit == CardSuit.Diamonds;
        }

        private async void PlayerCard_Checked(object sender, RoutedEventArgs e)
        {
            ToggleButton button = (ToggleButton)sender;
            PlayingCardItem item = (PlayingCardItem)button.DataContext;

            if (_phase == MatchPhase.Playing)
            {
                item.IsSelected = false;
                await SendPlayAsync(ResolveCardOf(item));
            }
        }

        private async void DiscardButton_Click(object sender, RoutedEventArgs e)
        {
            List<Card> selected = GetSelectedCards();

            if (selected.Count == CardsToDiscard)
            {
                matchMessagePanel.HidePanel();
                await SendDiscardAsync(selected);
            }
            else
            {
                matchMessagePanel.ShowError(Lang.Game_SelectTwoCardsMessage);
            }
        }

        private async void LeaveMatchButton_Click(object sender, RoutedEventArgs e)
        {
            if (_phase == MatchPhase.Finished)
            {
                NavigationService.Navigate(new Lobby());
            }
            else
            {
                await AbandonAndLeaveAsync();
            }
        }

        private void RulesButton_Click(object sender, RoutedEventArgs e)
        {
            _isShowingRules = true;
            NavigationService.Navigate(new Tutorial());
        }
    }
}