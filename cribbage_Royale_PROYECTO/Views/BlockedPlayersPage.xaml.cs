using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using CribbageRoyale.Contracts.DataContracts;
using cribbage_Royale_PROYECTO.Localization;
using cribbage_Royale_PROYECTO.Models;
using cribbage_Royale_PROYECTO.Properties.Langs;
using cribbage_Royale_PROYECTO.ServiceAccess;
using cribbage_Royale_PROYECTO.Session;
using cribbage_Royale_PROYECTO.Views.Dialogs;

namespace cribbage_Royale_PROYECTO.Views
{
    public partial class BlockedPlayersPage : Page
    {
        private readonly PlayerBlockingClient _blockingClient;

        public BlockedPlayersPage()
        {
            InitializeComponent();
            _blockingClient = ((App)Application.Current).PlayerBlockingClient;
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadBlockedPlayersAsync();
        }

        private async Task LoadBlockedPlayersAsync()
        {
            messagePanel.HidePanel();
            BlockResult result = await _blockingClient.GetBlockedPlayersAsync(CurrentSession.SessionToken);

            if (result.Succeeded)
            {
                ShowBlockedPlayers(result.BlockedPlayers);
            }
            else
            {
                messagePanel.ShowError(BlockMessages.Resolve(result));
            }
        }

        private void ShowBlockedPlayers(BlockedPlayer[] blockedPlayers)
        {
            List<BlockedPlayerItem> items = blockedPlayers.Select(BuildItem).ToList();
            blockedPlayersDataGrid.ItemsSource = items;

            if (items.Count == 0)
            {
                messagePanel.ShowInformation(Lang.BlockedPlayers_NoBlocksMessage);
            }
        }

        private BlockedPlayerItem BuildItem(BlockedPlayer blockedPlayer)
        {
            BlockedPlayerItem item = new BlockedPlayerItem();
            item.AccountId = blockedPlayer.Account.AccountId;
            item.DisplayName = blockedPlayer.Account.DisplayName;
            item.UserName = blockedPlayer.Account.UserName;
            item.BlockDateText = blockedPlayer.BlockedAtUtc.ToLocalTime()
                .ToString(Lang.Global_LongDateFormat, CultureInfo.CurrentCulture);

            return item;
        }

        private async Task UnblockAsync(BlockedPlayerItem selectedPlayer)
        {
            BlockResult result = await _blockingClient.UnblockPlayerAsync(
                CurrentSession.SessionToken,
                selectedPlayer.AccountId);

            if (result.Succeeded)
            {
                MessageDialog.ShowSuccess(Window.GetWindow(this), Lang.Dialog_UnblockSuccessMessage);
                await LoadBlockedPlayersAsync();
            }
            else
            {
                MessageDialog.ShowError(Window.GetWindow(this), BlockMessages.Resolve(result));
            }
        }

        private async void UnblockButton_Click(object sender, RoutedEventArgs e)
        {
            Button unblockButton = (Button)sender;
            BlockedPlayerItem selectedPlayer = (BlockedPlayerItem)unblockButton.DataContext;
            bool confirmed = MessageDialog.ShowConfirmation(
                Window.GetWindow(this),
                string.Format(CultureInfo.CurrentCulture, Lang.Dialog_ConfirmUnblockMessageFormat, selectedPlayer.DisplayName));

            if (confirmed)
            {
                await UnblockAsync(selectedPlayer);
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.GoBack();
        }
    }
}
