using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using cribbage_Royale_PROYECTO.Localization;
using cribbage_Royale_PROYECTO.Properties.Langs;
using cribbage_Royale_PROYECTO.ServiceAccess;
using cribbage_Royale_PROYECTO.Views.Dialogs;

namespace cribbage_Royale_PROYECTO.Views
{
    public partial class RecoverPasswordPage : Page
    {
        private const string EmailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";

        private readonly AccountRegistrationClient _registrationClient;

        public RecoverPasswordPage()
        {
            InitializeComponent();
            _registrationClient = ((App)Application.Current).AccountRegistrationClient;
            emailTextBox.Focus();
        }

        private string GetEmail()
        {
            return emailTextBox.Text.Trim();
        }

        private bool IsEmailEmpty()
        {
            return string.IsNullOrWhiteSpace(GetEmail());
        }

        private bool IsEmailFormatValid()
        {
            return Regex.IsMatch(GetEmail(), EmailPattern);
        }

        private void ShowResetPasswordPage()
        {
            NavigationService.Navigate(new ResetPasswordPage(GetEmail()));
        }

        private void ReturnToLogin()
        {
            NavigationService.Navigate(new Login());
        }

        private async Task RequestPasswordResetAsync()
        {
            sendCodeButton.IsEnabled = false;
            RegistrationResult result = await _registrationClient.RequestPasswordResetAsync(
                GetEmail(),
                LanguageManager.CurrentCultureCode);
            sendCodeButton.IsEnabled = true;

            if (result.Succeeded)
            {
                recoverMessagePanel.HidePanel();
                ShowResetPasswordPage();
            }
            else
            {
                recoverMessagePanel.ShowError(RegistrationMessages.Resolve(result));
            }
        }

        private async void SendCodeButton_Click(object sender, RoutedEventArgs e)
        {
            if (IsEmailEmpty())
            {
                recoverMessagePanel.ShowError(Lang.RecoverPassword_EmptyEmailMessage);
            }
            else if (!IsEmailFormatValid())
            {
                recoverMessagePanel.ShowError(Lang.RecoverPassword_InvalidEmailMessage);
            }
            else
            {
                await RequestPasswordResetAsync();
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            bool cancellationConfirmed = MessageDialog.ShowConfirmation(
                Window.GetWindow(this),
                Lang.RecoverPassword_CancelConfirmationMessage);

            if (cancellationConfirmed)
            {
                ReturnToLogin();
            }
        }
    }
}