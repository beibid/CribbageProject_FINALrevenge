using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using cribbage_Royale_PROYECTO.Localization;
using cribbage_Royale_PROYECTO.Models;
using cribbage_Royale_PROYECTO.Properties.Langs;
using cribbage_Royale_PROYECTO.ServiceAccess;
using cribbage_Royale_PROYECTO.Views.Controls;

namespace cribbage_Royale_PROYECTO.Views
{
    public partial class AwaitingVerificationPage : Page
    {
        private readonly AccountRegistrationClient _registrationClient;
        private readonly ResendButtonCooldown _resendCooldown;
        private readonly string _email;
        private readonly VerificationNotice _notice;

        public AwaitingVerificationPage(string email, VerificationNotice notice)
        {
            InitializeComponent();
            _registrationClient = ((App)Application.Current).AccountRegistrationClient;
            _email = email;
            _notice = notice;
            _resendCooldown = new ResendButtonCooldown(resendButton);
            ShowNotice();
            ShowAvailableOptions();
            StartResendWaitAfterRegistration();
        }

        private string GetDisplayEmail()
        {
            string displayEmail = Lang.AwaitingVerification_UnknownEmail;

            if (!string.IsNullOrWhiteSpace(_email))
            {
                displayEmail = _email;
            }

            return displayEmail;
        }

        private string GetCodeSentText()
        {
            return string.Format(
                CultureInfo.CurrentCulture,
                Lang.AwaitingVerification_CodeSentFormat,
                GetDisplayEmail());
        }

        private string GetNoticeText()
        {
            string noticeText;

            switch (_notice)
            {
                case VerificationNotice.AccountAlreadyPending:
                    noticeText = Lang.AwaitingVerification_AccountAlreadyPending;
                    break;
                case VerificationNotice.EmailNotSent:
                    noticeText = Lang.AwaitingVerification_EmailNotSent;
                    break;
                case VerificationNotice.AccountNotVerified:
                    noticeText = Lang.AwaitingVerification_AccountNotVerified;
                    break;
                case VerificationNotice.CodeSent:
                default:
                    noticeText = GetCodeSentText();
                    break;
            }

            return noticeText;
        }

        private void ShowNotice()
        {
            noticeTextBlock.Text = GetNoticeText();
        }

        private void ShowAvailableOptions()
        {
            if (_notice == VerificationNotice.EmailNotSent)
            {
                alreadyVerifiedButton.Visibility = Visibility.Collapsed;
                closeButton.Visibility = Visibility.Visible;
            }
            else
            {
                alreadyVerifiedButton.Visibility = Visibility.Visible;
                closeButton.Visibility = Visibility.Collapsed;
            }
        }

        private void StartResendWaitAfterRegistration()
        {
            if (_notice == VerificationNotice.CodeSent || _notice == VerificationNotice.EmailNotSent)
            {
                _resendCooldown.Start();
            }
        }

        private void ShowVerificationOption()
        {
            alreadyVerifiedButton.Visibility = Visibility.Visible;
            closeButton.Visibility = Visibility.Collapsed;
        }

        private void ShowResendResult(RegistrationResult result)
        {
            if (result.Succeeded && result.IsCodeSent)
            {
                verificationMessagePanel.ShowInformation(GetCodeSentText());
                ShowVerificationOption();
            }
            else if (result.Succeeded)
            {
                verificationMessagePanel.ShowError(Lang.AwaitingVerification_EmailNotSent);
            }
            else
            {
                verificationMessagePanel.ShowError(RegistrationMessages.Resolve(result));
            }
        }

        private void AlreadyVerifiedButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new VerifyAccountPage(_email));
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

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new Login());
        }
    }
}