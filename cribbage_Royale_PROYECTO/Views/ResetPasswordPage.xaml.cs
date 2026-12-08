using System;
using System.Globalization;
using System.Text.RegularExpressions;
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
    public partial class ResetPasswordPage : Page
    {
        private const string PasswordPattern = @"^(?=.*[A-Za-z])(?=.*\d).{8,64}$";

        private readonly AccountRegistrationClient _registrationClient;
        private readonly string _email;
        private readonly ResendButtonCooldown _resendCooldown;

        public ResetPasswordPage(string email)
        {
            InitializeComponent();
            _registrationClient = ((App)Application.Current).AccountRegistrationClient;
            _email = email;
            _resendCooldown = new ResendButtonCooldown(resendCodeButton);
            ShowEmail();
            _resendCooldown.Start();
            verificationCodeTextBox.Focus();
        }

        private void ShowEmail()
        {
            emailTextBlock.Text = string.Format(
                CultureInfo.CurrentCulture,
                Lang.ResetPassword_EmailFormat,
                _email);
        }

        private string GetVerificationCode()
        {
            return verificationCodeTextBox.Text.Trim();
        }

        private string GetNewPassword()
        {
            return newPasswordBox.Password;
        }

        private string GetConfirmedPassword()
        {
            return confirmPasswordBox.Password;
        }

        private bool AreFieldsEmpty()
        {
            bool areEmpty = false;

            if (string.IsNullOrWhiteSpace(GetVerificationCode())
                || string.IsNullOrWhiteSpace(GetNewPassword())
                || string.IsNullOrWhiteSpace(GetConfirmedPassword()))
            {
                areEmpty = true;
            }

            return areEmpty;
        }

        private bool IsPasswordFormatValid()
        {
            return Regex.IsMatch(GetNewPassword(), PasswordPattern);
        }

        private bool DoPasswordsMatch()
        {
            return string.Equals(GetNewPassword(), GetConfirmedPassword(), StringComparison.Ordinal);
        }

        private void ClearPasswordFields()
        {
            newPasswordBox.Clear();
            confirmPasswordBox.Clear();
            newPasswordBox.Focus();
        }

        private void ReturnToLogin()
        {
            NavigationService.Navigate(new Login());
        }

        private void CompletePasswordReset()
        {
            resetMessagePanel.HidePanel();
            MessageDialog.ShowSuccess(Window.GetWindow(this), Lang.ResetPassword_SuccessMessage);
            ReturnToLogin();
        }

        private string ResolveResetFailureMessage(RegistrationResult result)
        {
            string message = RegistrationMessages.Resolve(result);

            if (result.Failure == RegistrationFailure.InvalidCode)
            {
                message = Lang.ResetPassword_InvalidCodeMessage;
            }
            else if (result.Failure == RegistrationFailure.ExpiredCode)
            {
                message = Lang.ResetPassword_ExpiredCodeMessage;
            }
            else if (result.Failure == RegistrationFailure.InvalidPassword)
            {
                message = Lang.ResetPassword_InvalidPasswordMessage;
            }

            return message;
        }

        private async Task ResetPasswordAsync()
        {
            resetButton.IsEnabled = false;
            RegistrationResult result = await _registrationClient.ResetPasswordAsync(
                _email,
                GetVerificationCode(),
                GetNewPassword());
            resetButton.IsEnabled = true;

            if (result.Succeeded)
            {
                CompletePasswordReset();
            }
            else
            {
                resetMessagePanel.ShowError(ResolveResetFailureMessage(result));
            }
        }

        private void ShowResendResult(RegistrationResult result)
        {
            if (result.Succeeded)
            {
                resetMessagePanel.ShowInformation(Lang.ResetPassword_CodeResentMessage);
            }
            else
            {
                resetMessagePanel.ShowError(RegistrationMessages.Resolve(result));
            }
        }

        private async void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            if (AreFieldsEmpty())
            {
                resetMessagePanel.ShowError(Lang.ResetPassword_EmptyFieldsMessage);
            }
            else if (!IsPasswordFormatValid())
            {
                resetMessagePanel.ShowError(Lang.ResetPassword_InvalidPasswordMessage);
            }
            else if (!DoPasswordsMatch())
            {
                resetMessagePanel.ShowError(Lang.ResetPassword_PasswordsDoNotMatchMessage);
                ClearPasswordFields();
            }
            else
            {
                await ResetPasswordAsync();
            }
        }

        private async void ResendCodeButton_Click(object sender, RoutedEventArgs e)
        {
            _resendCooldown.BeginRequest();
            RegistrationResult result = await _registrationClient.RequestPasswordResetAsync(
                _email,
                LanguageManager.CurrentCultureCode);
            _resendCooldown.EndRequest(result.Succeeded);

            ShowResendResult(result);
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            bool cancellationConfirmed = MessageDialog.ShowConfirmation(
                Window.GetWindow(this),
                Lang.ResetPassword_CancelConfirmationMessage);

            if (cancellationConfirmed)
            {
                ReturnToLogin();
            }
        }
    }
}
