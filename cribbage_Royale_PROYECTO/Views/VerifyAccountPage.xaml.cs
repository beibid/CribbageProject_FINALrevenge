using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using CribbageRoyale.Contracts.FaultContracts;
using cribbage_Royale_PROYECTO.Localization;
using cribbage_Royale_PROYECTO.Properties.Langs;
using cribbage_Royale_PROYECTO.ServiceAccess;
using cribbage_Royale_PROYECTO.Views.Controls;
using cribbage_Royale_PROYECTO.Views.Dialogs;

namespace cribbage_Royale_PROYECTO.Views
{
    public partial class VerifyAccountPage : Page
    {
        private readonly AccountRegistrationClient _registrationClient;
        private readonly ResendButtonCooldown _resendCooldown;
        private readonly string _email;

        public VerifyAccountPage(string email)
        {
            InitializeComponent();
            _registrationClient = ((App)Application.Current).AccountRegistrationClient;
            _email = email;
            _resendCooldown = new ResendButtonCooldown(resendButton);
            ShowSubtitle();
            verificationCodeTextBox.Focus();
        }

        private string GetDisplayEmail()
        {
            string displayEmail = Lang.VerifyAccount_UnknownEmail;

            if (!string.IsNullOrWhiteSpace(_email))
            {
                displayEmail = _email;
            }

            return displayEmail;
        }

        private void ShowSubtitle()
        {
            subtitleTextBlock.Text = string.Format(
                CultureInfo.CurrentCulture,
                Lang.VerifyAccount_SubtitleFormat,
                GetDisplayEmail());
        }

        private string GetVerificationCode()
        {
            return verificationCodeTextBox.Text.Trim();
        }

        private bool IsVerificationCodeEmpty()
        {
            return string.IsNullOrWhiteSpace(GetVerificationCode());
        }

        private void ShowVerificationSuccess()
        {
            verificationMessagePanel.HidePanel();
            MessageDialog.ShowSuccess(Window.GetWindow(this), Lang.VerifyAccount_SuccessMessage);
            NavigationService.Navigate(new Login());
        }

        private void ProcessVerificationResult(RegistrationResult result)
        {
            if (result.Succeeded)
            {
                ShowVerificationSuccess();
            }
            else if (result.Failure == RegistrationFailure.AlreadyVerified)
            {
                verificationMessagePanel.ShowInformation(Lang.VerifyAccount_AlreadyVerifiedMessage);
            }
            else
            {
                verificationMessagePanel.ShowError(RegistrationMessages.Resolve(result));
            }
        }

        private async Task VerifyCodeAsync()
        {
            RegistrationResult result = await _registrationClient.VerifyAccountAsync(_email, GetVerificationCode());

            ProcessVerificationResult(result);
        }

        private void ShowResendResult(RegistrationResult result)
        {
            if (result.Succeeded && result.IsCodeSent)
            {
                verificationMessagePanel.ShowInformation(string.Format(
                    CultureInfo.CurrentCulture,
                    Lang.VerifyAccount_CodeResentFormat,
                    GetDisplayEmail()));
            }
            else if (result.Succeeded)
            {
                verificationMessagePanel.ShowError(Lang.VerifyAccount_ResendFailedMessage);
            }
            else
            {
                verificationMessagePanel.ShowError(RegistrationMessages.Resolve(result));
            }
        }

        private async void VerifyButton_Click(object sender, RoutedEventArgs e)
        {
            if (IsVerificationCodeEmpty())
            {
                verificationMessagePanel.ShowError(Lang.VerifyAccount_EmptyCodeMessage);
            }
            else
            {
                await VerifyCodeAsync();
            }
        }

        private async void ResendButton_Click(object sender, RoutedEventArgs e)
        {
            _resendCooldown.BeginRequest();
            RegistrationResult result = await _registrationClient.ResendVerificationCodeAsync(
                _email,
                LanguageManager.CurrentCultureCode);
            _resendCooldown.EndRequest(result.Succeeded);

            ShowResendResult(result);
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new Login());
        }
    }
}
