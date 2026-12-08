using CribbageRoyale.Contracts.DataContracts;
using cribbage_Royale_PROYECTO.Localization;
using cribbage_Royale_PROYECTO.Models;
using cribbage_Royale_PROYECTO.Properties.Langs;
using cribbage_Royale_PROYECTO.ServiceAccess;
using cribbage_Royale_PROYECTO.Session;
using cribbage_Royale_PROYECTO.Views.Dialogs;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace cribbage_Royale_PROYECTO.Views
{
    public partial class ReportPlayerPage : Page
    {
        private readonly PlayerReportClient _reportClient;
        private readonly PlayerBlockingClient _blockingClient;
        private readonly int _reportedAccountId;

        public ReportPlayerPage(int reportedAccountId, string reportedDisplayName)
        {
            InitializeComponent();
            _reportClient = ((App)Application.Current).PlayerReportClient;
            _blockingClient = ((App)Application.Current).PlayerBlockingClient;
            _reportedAccountId = reportedAccountId;
            reportedUsernameTextBlock.Text = string.Format(Lang.ReportPlayer_ReportedUsernameFormat, reportedDisplayName);
            reasonComboBox.ItemsSource = BuildReasonItems();
        }

        private List<ReportReasonItem> BuildReasonItems()
        {
            List<ReportReasonItem> items = new List<ReportReasonItem>();
            items.Add(new ReportReasonItem { DisplayText = Lang.ReportPlayer_ReasonMisconduct, Reason = ReportReasonKind.Misconduct });
            items.Add(new ReportReasonItem { DisplayText = Lang.ReportPlayer_ReasonCheating, Reason = ReportReasonKind.Cheating });
            items.Add(new ReportReasonItem { DisplayText = Lang.ReportPlayer_ReasonOffensiveName, Reason = ReportReasonKind.OffensiveName });
            return items;
        }

        private async void SubmitReportButton_Click(object sender, RoutedEventArgs e)
        {
            await SubmitReportAsync(false);
        }

        private async void SubmitAndBlockButton_Click(object sender, RoutedEventArgs e)
        {
            await SubmitReportAsync(true);
        }

        private async Task SubmitReportAsync(bool alsoBlock)
        {
            messagePanel.HidePanel();
            ReportReasonItem selectedReason = (ReportReasonItem)reasonComboBox.SelectedItem;
            if (selectedReason == null)
            {
                messagePanel.ShowWarning(Lang.ReportPlayer_MissingReasonMessage);
            }
            else
            {
                ReportResult result = await _reportClient.ReportPlayerAsync(
                    CurrentSession.SessionToken,
                    BuildReport(selectedReason.Reason));

                await ProcessReportResultAsync(result, alsoBlock);
            }
        }

        private PlayerReport BuildReport(ReportReasonKind reason)
        {
            PlayerReport report = new PlayerReport();
            report.ReportedAccountId = _reportedAccountId;
            report.Reason = reason;
            report.Comment = commentTextBox.Text.Trim();
            return report;
        }

        private async Task ProcessReportResultAsync(ReportResult result, bool alsoBlock)
        {
            if (result.Succeeded && result.Receipt.WasAlreadyReported)
            {
                messagePanel.ShowInformation(string.Format(
                    CultureInfo.CurrentCulture,
                    Lang.ReportPlayer_DuplicateReportMessageFormat,
                    result.Receipt.Folio));
            }
            else if (result.Succeeded)
            {
                await CompleteReportAsync(result.Receipt.Folio, alsoBlock);
            }
            else if (result.Reason == ServiceFailureReason.RequestRejected)
            {
                messagePanel.ShowWarning(ReportMessages.Resolve(result));
            }
            else
            {
                messagePanel.ShowError(ReportMessages.Resolve(result));
            }
        }

        private async Task CompleteReportAsync(string folio, bool alsoBlock)
        {
            if (alsoBlock)
            {
                await BlockReportedPlayerAsync();
            }

            MessageDialog.ShowSuccess(
                Window.GetWindow(this),
                string.Format(CultureInfo.CurrentCulture, Lang.ReportPlayer_SuccessMessageFormat, folio));
            NavigationService.GoBack();
        }

        private async Task BlockReportedPlayerAsync()
        {
            BlockResult result = await _blockingClient.BlockPlayerAsync(
                CurrentSession.SessionToken,
                _reportedAccountId);

            if (!result.Succeeded)
            {
                MessageDialog.ShowError(Window.GetWindow(this), BlockMessages.Resolve(result));
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.GoBack();
        }
    }
}
