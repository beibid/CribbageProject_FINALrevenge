using cribbage_Royale_DataAccess.DataAccess;
using CribbageRoyale.Contracts.DataContracts;
using cribbage_Royale_PROYECTO.Localization;
using cribbage_Royale_PROYECTO.Models;
using cribbage_Royale_PROYECTO.Properties.Langs;
using cribbage_Royale_PROYECTO.ServiceAccess;
using cribbage_Royale_PROYECTO.Session;
using cribbage_Royale_PROYECTO.Views.Dialogs;
using System;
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
        private readonly BlockRepository _blockRepository;
        private readonly UserRepository _userRepository;
        private readonly int _reportedAccountId;

        public ReportPlayerPage(int reportedAccountId, string reportedDisplayName)
        {
            InitializeComponent();
            _reportClient = ((App)Application.Current).PlayerReportClient;
            _blockRepository = new BlockRepository();
            _userRepository = new UserRepository();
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

                ProcessReportResult(result, alsoBlock);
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

        private void ProcessReportResult(ReportResult result, bool alsoBlock)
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
                CompleteReport(result.Receipt.Folio, alsoBlock);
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

        private void CompleteReport(string folio, bool alsoBlock)
        {
            if (alsoBlock)
            {
                BlockReportedPlayer();
            }
            MessageDialog.ShowSuccess(
                Window.GetWindow(this),
                string.Format(CultureInfo.CurrentCulture, Lang.ReportPlayer_SuccessMessageFormat, folio));
            NavigationService.GoBack();
        }

        private void BlockReportedPlayer()
        {
            try
            {
                _blockRepository.BlockPlayer(_userRepository.GetUserId(CurrentSession.Email), _reportedAccountId);
            }
            catch (Exception dataAccessException)
            {
                MessageDialog.ShowError(Window.GetWindow(this), Lang.Dialog_DatabaseAccessErrorMessage);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.GoBack();
        }
    }
}
