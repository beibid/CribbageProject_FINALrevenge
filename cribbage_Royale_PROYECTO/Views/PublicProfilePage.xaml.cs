using System;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using cribbage_Royale_DataAccess.DataAccess;
using CribbageRoyale.Contracts.DataContracts;
using cribbage_Royale_PROYECTO.Localization;
using cribbage_Royale_PROYECTO.Properties.Langs;
using cribbage_Royale_PROYECTO.ServiceAccess;
using cribbage_Royale_PROYECTO.Session;
using cribbage_Royale_PROYECTO.Views.Dialogs;

namespace cribbage_Royale_PROYECTO.Views
{
    public partial class PublicProfilePage : Page
    {
        private readonly BlockRepository _blockRepository;
        private readonly UserRepository _userRepository;
        private readonly PlayerProfileClient _profileClient;
        private readonly FriendRequestsClient _friendRequestsClient;
        private readonly FriendListClient _friendListClient;
        private readonly int _targetAccountId;
        private PublicProfile _profile;

        public PublicProfilePage(int targetAccountId)
        {
            InitializeComponent();
            _blockRepository = new BlockRepository();
            _userRepository = new UserRepository();
            _profileClient = ((App)Application.Current).PlayerProfileClient;
            _friendRequestsClient = ((App)Application.Current).FriendRequestsClient;
            _friendListClient = ((App)Application.Current).FriendListClient;
            _targetAccountId = targetAccountId;
            _profile = new PublicProfile();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadProfileAsync();
        }

        private async Task LoadProfileAsync()
        {
            messagePanel.HidePanel();
            PublicProfileResult result = await _profileClient.GetPublicProfileAsync(
                CurrentSession.SessionToken,
                _targetAccountId);

            if (result.Succeeded)
            {
                _profile = result.Profile;
                ShowProfile();
                UpdateActionButtons(_profile.Relationship);
            }
            else
            {
                MessageDialog.ShowError(Window.GetWindow(this), ProfileMessages.Resolve(result));
            }
        }

        private void ShowProfile()
        {
            displayNameTextBlock.Text = _profile.Account.DisplayName;
            usernameTextBlock.Text = _profile.Account.UserName;
            skillLevelTextBlock.Text = string.Format(
                CultureInfo.CurrentCulture,
                Lang.PublicProfile_SkillLevelFormat,
                _profile.SkillLevel);
            matchesPlayedTextBlock.Text = string.Format(
                CultureInfo.CurrentCulture,
                Lang.PublicProfile_MatchesPlayedFormat,
                _profile.MatchesPlayed,
                _profile.Wins);
            winPercentageTextBlock.Text = string.Format(
                CultureInfo.CurrentCulture,
                Lang.PublicProfile_WinPercentageFormat,
                _profile.WinPercentage);
            registrationDateTextBlock.Text = string.Format(
                CultureInfo.CurrentCulture,
                Lang.PublicProfile_RegistrationDateFormat,
                _profile.RegisteredAtUtc.ToLocalTime().ToString(Lang.Global_LongDateFormat, CultureInfo.CurrentCulture));
        }

        private void UpdateActionButtons(RelationshipKind relationship)
        {
            addFriendButton.Visibility = Visibility.Collapsed;
            cancelRequestButton.Visibility = Visibility.Collapsed;
            acceptRequestButton.Visibility = Visibility.Collapsed;
            rejectRequestButton.Visibility = Visibility.Collapsed;
            removeFriendButton.Visibility = Visibility.Collapsed;
            unblockButton.Visibility = Visibility.Collapsed;
            blockButton.Visibility = Visibility.Visible;
            if (relationship == RelationshipKind.Friend)
            {
                removeFriendButton.Visibility = Visibility.Visible;
            }
            else if (relationship == RelationshipKind.RequestSent)
            {
                cancelRequestButton.Visibility = Visibility.Visible;
            }
            else if (relationship == RelationshipKind.RequestReceived)
            {
                acceptRequestButton.Visibility = Visibility.Visible;
                rejectRequestButton.Visibility = Visibility.Visible;
            }
            else if (relationship == RelationshipKind.Blocked)
            {
                unblockButton.Visibility = Visibility.Visible;
                blockButton.Visibility = Visibility.Collapsed;
            }
            else
            {
                addFriendButton.Visibility = Visibility.Visible;
            }
        }

        private async Task ProcessFriendshipResultAsync(
            FriendshipOperationResult result,
            string successMessage,
            string errorMessage)
        {
            if (result.Succeeded)
            {
                MessageDialog.ShowSuccess(Window.GetWindow(this), successMessage);
            }
            else if (result.Reason == ServiceFailureReason.RequestRejected)
            {
                MessageDialog.ShowWarning(
                    Window.GetWindow(this),
                    FriendRequestMessages.ResolveRejection(result.Failure.Value));
            }
            else
            {
                MessageDialog.ShowError(Window.GetWindow(this), errorMessage);
            }

            await LoadProfileAsync();
        }

        private string ResolveResponseMessage(bool isAccepted)
        {
            string message = Lang.Dialog_RequestRejectedMessage;

            if (isAccepted)
            {
                message = Lang.Dialog_NowFriendsMessage;
            }

            return message;
        }

        private async void AddFriendButton_Click(object sender, RoutedEventArgs e)
        {
            bool confirmed = MessageDialog.ShowConfirmation(
                Window.GetWindow(this),
                string.Format(Lang.Dialog_ConfirmSendRequestMessageFormat, displayNameTextBlock.Text));

            if (confirmed)
            {
                FriendshipOperationResult result = await _friendRequestsClient.SendFriendRequestAsync(
                    CurrentSession.SessionToken,
                    _targetAccountId);

                await ProcessFriendshipResultAsync(
                    result,
                    Lang.Dialog_FriendRequestSentMessage,
                    Lang.AddFriend_RequestErrorMessage);
            }
        }

        private async void CancelRequestButton_Click(object sender, RoutedEventArgs e)
        {
            bool confirmed = MessageDialog.ShowConfirmation(Window.GetWindow(this), string.Format(Lang.Dialog_ConfirmCancelRequestMessageFormat, displayNameTextBlock.Text));
            if (confirmed)
            {
                FriendshipOperationResult result = await _friendRequestsClient.CancelFriendRequestAsync(
                    CurrentSession.SessionToken,
                    _profile.PendingRequestId);

                await ProcessFriendshipResultAsync(
                    result,
                    Lang.Dialog_RequestCancelledMessage,
                    Lang.FriendRequests_ProcessingErrorMessage);
            }
        }

        private async void AcceptRequestButton_Click(object sender, RoutedEventArgs e)
        {
            bool confirmed = MessageDialog.ShowConfirmation(Window.GetWindow(this), string.Format(Lang.Dialog_ConfirmAcceptRequestMessageFormat, displayNameTextBlock.Text));
            if (confirmed)
            {
                await RespondToRequestAsync(true);
            }
        }

        private async void RejectRequestButton_Click(object sender, RoutedEventArgs e)
        {
            bool confirmed = MessageDialog.ShowConfirmation(Window.GetWindow(this), string.Format(Lang.Dialog_ConfirmRejectRequestMessageFormat, displayNameTextBlock.Text));
            if (confirmed)
            {
                await RespondToRequestAsync(false);
            }
        }

        private async Task RespondToRequestAsync(bool isAccepted)
        {
            FriendshipOperationResult result = await _friendRequestsClient.RespondToFriendRequestAsync(
                CurrentSession.SessionToken,
                _profile.PendingRequestId,
                isAccepted);

            await ProcessFriendshipResultAsync(
                result,
                ResolveResponseMessage(isAccepted),
                Lang.FriendRequests_ProcessingErrorMessage);
        }

        private async void RemoveFriendButton_Click(object sender, RoutedEventArgs e)
        {
            bool confirmed = MessageDialog.ShowConfirmation(Window.GetWindow(this), string.Format(Lang.Dialog_ConfirmRemoveFriendMessageFormat, displayNameTextBlock.Text));
            if (confirmed)
            {
                FriendshipOperationResult result = await _friendListClient.RemoveFriendAsync(
                    CurrentSession.SessionToken,
                    _targetAccountId);

                await ProcessFriendshipResultAsync(
                    result,
                    Lang.Dialog_FriendRemovedMessage,
                    Lang.Friends_RemoveErrorMessage);
            }
        }

        private async void BlockButton_Click(object sender, RoutedEventArgs e)
        {
            bool confirmed = MessageDialog.ShowConfirmation(Window.GetWindow(this), string.Format(Lang.Dialog_ConfirmBlockMessageFormat, displayNameTextBlock.Text));
            if (confirmed)
            {
                try
                {
                    _blockRepository.BlockPlayer(_userRepository.GetUserId(CurrentSession.Email), _targetAccountId);
                    MessageDialog.ShowSuccess(Window.GetWindow(this), Lang.Dialog_PlayerBlockedMessage);
                    await LoadProfileAsync();
                }
                catch (Exception dataAccessException)
                {
                    MessageDialog.ShowError(Window.GetWindow(this), Lang.Dialog_DatabaseAccessErrorMessage);
                }
            }
        }

        private async void UnblockButton_Click(object sender, RoutedEventArgs e)
        {
            bool confirmed = MessageDialog.ShowConfirmation(Window.GetWindow(this), string.Format(Lang.Dialog_ConfirmUnblockMessageFormat, displayNameTextBlock.Text));
            if (confirmed)
            {
                try
                {
                    _blockRepository.UnblockPlayer(_userRepository.GetUserId(CurrentSession.Email), _targetAccountId);
                    MessageDialog.ShowSuccess(Window.GetWindow(this), Lang.Dialog_UnblockSuccessMessage);
                    await LoadProfileAsync();
                }
                catch (Exception dataAccessException)
                {
                    MessageDialog.ShowError(Window.GetWindow(this), Lang.Dialog_DatabaseAccessErrorMessage);
                }
            }
        }

        private void ReportButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new ReportPlayerPage(_targetAccountId, displayNameTextBlock.Text, null));
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.GoBack();
        }
    }
}
