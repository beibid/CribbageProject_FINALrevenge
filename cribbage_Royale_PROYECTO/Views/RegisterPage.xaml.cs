using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using CribbageRoyale.Contracts.FaultContracts;
using cribbage_Royale_PROYECTO.Localization;
using cribbage_Royale_PROYECTO.Models;
using cribbage_Royale_PROYECTO.Properties.Langs;
using cribbage_Royale_PROYECTO.ServiceAccess;
using cribbage_Royale_PROYECTO.Views.Dialogs;

namespace cribbage_Royale_PROYECTO.Views
{
    public partial class RegisterPage : Page
    {
        private const string UsernamePattern = @"^[A-Za-z0-9_]{3,16}$";
        private const string EmailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
        private const int MinimumPasswordLength = 8;

        private readonly AccountRegistrationClient _registrationClient;

        public RegisterPage()
        {
            InitializeComponent();
            _registrationClient = ((App)Application.Current).AccountRegistrationClient;
            usernameTextBox.Focus();
        }

        private string GetUsername()
        {
            return usernameTextBox.Text.Trim();
        }

        private string GetEmail()
        {
            return emailTextBox.Text.Trim();
        }

        private string GetPassword()
        {
            return passwordBox.Password;
        }

        private string GetConfirmedPassword()
        {
            return confirmPasswordBox.Password;
        }

        private bool IsFormIncomplete()
        {
            bool isIncomplete = false;

            if (string.IsNullOrWhiteSpace(GetUsername()) || string.IsNullOrWhiteSpace(GetEmail())
                || string.IsNullOrEmpty(GetPassword()) || string.IsNullOrEmpty(GetConfirmedPassword()))
            {
                isIncomplete = true;
            }

            return isIncomplete;
        }

        private bool IsUsernameFormatValid()
        {
            return Regex.IsMatch(GetUsername(), UsernamePattern);
        }

        private bool IsEmailFormatValid()
        {
            return Regex.IsMatch(GetEmail(), EmailPattern);
        }

        private bool IsPasswordFormatValid()
        {
            string password = GetPassword();
            bool isValidPassword = false;

            if (password.Length >= MinimumPasswordLength
                && password.Any(char.IsLetter)
                && password.Any(char.IsDigit))
            {
                isValidPassword = true;
            }

            return isValidPassword;
        }

        private bool DoPasswordsMatch()
        {
            return string.Equals(GetPassword(), GetConfirmedPassword(),
                StringComparison.Ordinal);
        }

        private void ClearPasswordFields()
        {
            passwordBox.Clear();
            confirmPasswordBox.Clear();
            passwordBox.Focus();
        }

        private void ClearForm()
        {
            usernameTextBox.Clear();
            emailTextBox.Clear();
            passwordBox.Clear();
            confirmPasswordBox.Clear();
            registerMessagePanel.HidePanel();
        }

        private void ShowAwaitingVerificationPage(VerificationNotice notice)
        {
            registerMessagePanel.HidePanel();
            NavigationService.Navigate(new AwaitingVerificationPage(GetEmail(), notice));
        }

        private VerificationNotice ResolveNotice(bool isCodeSent)
        {
            VerificationNotice notice = VerificationNotice.EmailNotSent;

            if (isCodeSent)
            {
                notice = VerificationNotice.CodeSent;
            }

            return notice;
        }

        private void CompleteRegistration(bool isCodeSent)
        {
            MessageDialog.ShowSuccess(Window.GetWindow(this), Lang.Register_SuccessMessage);
            ShowAwaitingVerificationPage(ResolveNotice(isCodeSent));
        }

        private void ProcessRegistrationResult(RegistrationResult result)
        {
            if (result.Succeeded)
            {
                CompleteRegistration(result.IsCodeSent);
            }
            else if (result.Failure == RegistrationFailure.PendingVerification)
            {
                ShowAwaitingVerificationPage(VerificationNotice.AccountAlreadyPending);
            }
            else if (result.Reason == ServiceFailureReason.RequestRejected)
            {
                registerMessagePanel.ShowError(RegistrationMessages.Resolve(result));
            }
            else
            {
                MessageDialog.ShowError(Window.GetWindow(this), RegistrationMessages.Resolve(result));
            }
        }

        private async Task SaveAccountAsync()
        {
            RegistrationResult result = await _registrationClient.RegisterAccountAsync(
                GetUsername(),
                GetEmail(),
                GetPassword(),
                LanguageManager.CurrentCultureCode);

            ProcessRegistrationResult(result);
        }

        private async void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            if (IsFormIncomplete())
            {
                registerMessagePanel.ShowError(Lang.Register_EmptyFieldsMessage);
            }
            else if (!IsUsernameFormatValid())
            {
                registerMessagePanel.ShowError(Lang.Register_InvalidUsernameMessage);
            }
            else if (!IsEmailFormatValid())
            {
                registerMessagePanel.ShowError(Lang.Register_InvalidEmailMessage);
            }
            else if (!IsPasswordFormatValid())
            {
                registerMessagePanel.ShowError(Lang.Register_InvalidPasswordMessage);
            }
            else if (!DoPasswordsMatch())
            {
                registerMessagePanel.ShowError(Lang.Register_PasswordsDoNotMatchMessage);
                ClearPasswordFields();
            }
            else
            {
                await SaveAccountAsync();
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            bool cancellationConfirmed = MessageDialog.ShowConfirmation(
                Window.GetWindow(this),
                Lang.Register_CancelConfirmationMessage);

            if (cancellationConfirmed)
            {
                ClearForm();
                NavigationService.Navigate(new Login());
            }
        }
    }
}