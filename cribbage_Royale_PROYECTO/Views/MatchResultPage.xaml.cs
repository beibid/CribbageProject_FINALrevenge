using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CribbageRoyale.Contracts.DataContracts;
using cribbage_Royale_PROYECTO.Properties.Langs;

namespace cribbage_Royale_PROYECTO.Views
{
    public partial class MatchResultPage : Page
    {
        private const int WinningScore = 61;
        private const string ScoreBarFormat = "{0} / {1}";

        private readonly MatchState _state;

        public MatchResultPage(MatchState state)
        {
            InitializeComponent();
            _state = state;
            ShowOutcome();
            ShowScores();
        }

        private void ShowOutcome()
        {
            outcomeTextBlock.Text = Lang.MatchResult_DefeatTitle;
            outcomeTextBlock.Foreground = (Brush)FindResource("CoralBrush");
            detailTextBlock.Text = string.Format(
                CultureInfo.CurrentCulture,
                Lang.MatchResult_OpponentFormat,
                ResolveOpponentName());

            if (_state.WinnerAccountId == 0)
            {
                outcomeTextBlock.Text = Lang.Game_MatchCancelled;
                outcomeTextBlock.Foreground = (Brush)FindResource("MutedTextBrush");
                detailTextBlock.Text = Lang.Game_MatchCancelledMessage;
            }
            else if (_state.WinnerAccountId != _state.Rival.AccountId)
            {
                outcomeTextBlock.Text = Lang.MatchResult_VictoryTitle;
                outcomeTextBlock.Foreground = (Brush)FindResource("GoldBrush");
            }
        }

        private void ShowScores()
        {
            rivalNameTextBlock.Text = ResolveOpponentName();
            playerScoreTextBlock.Text = FormatScore(_state.OwnScore);
            rivalScoreTextBlock.Text = FormatScore(_state.RivalScore);
            FillScoreBar(playerScoreTrack, playerScoreFill, _state.OwnScore);
            FillScoreBar(rivalScoreTrack, rivalScoreFill, _state.RivalScore);
        }

        private string ResolveOpponentName()
        {
            string name = Lang.MatchResult_OpponentUnknown;

            if (_state.Rival != null && !string.IsNullOrWhiteSpace(_state.Rival.DisplayName))
            {
                name = _state.Rival.DisplayName;
            }

            return name;
        }

        private static string FormatScore(int score)
        {
            return string.Format(CultureInfo.CurrentCulture, ScoreBarFormat, score, WinningScore);
        }

        private static void FillScoreBar(Grid track, Border fill, int score)
        {
            fill.Width = track.Width * score / WinningScore;
        }

        private void BackToLobbyButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new Lobby());
        }
    }
}