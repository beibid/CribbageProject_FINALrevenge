using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using cribbage_Royale_PROYECTO.Localization;
using cribbage_Royale_PROYECTO.Logging;
using cribbage_Royale_PROYECTO.Properties.Langs;
using cribbage_Royale_PROYECTO.ServiceAccess;
using cribbage_Royale_PROYECTO.Views.Dialogs;
using Microsoft.Extensions.Logging;

namespace cribbage_Royale_PROYECTO
{
    public partial class App : Application
    {
        private ILogger _logger;
        private GameClientCallback _sessionCallback;
        private PlayerSessionClient _sessionClient;
        private FriendListClient _friendListClient;
        private FriendRequestsClient _friendRequestsClient;
        private FriendChatClient _friendChatClient;
        private ChatMessageStore _chatMessageStore;
        private MatchInvitationClient _matchInvitationClient;
        private MatchPlayClient _matchPlayClient;
        private PlayerProfileClient _playerProfileClient;
        private PlayerReportClient _playerReportClient;
        private AccountRegistrationClient _accountRegistrationClient;
        private PlayerBlockingClient _playerBlockingClient;

        public GameClientCallback SessionCallback
        {
            get { return _sessionCallback; }
        }

        public PlayerSessionClient SessionClient
        {
            get { return _sessionClient; }
        }

        public FriendListClient FriendListClient
        {
            get { return _friendListClient; }
        }

        public FriendRequestsClient FriendRequestsClient
        {
            get { return _friendRequestsClient; }
        }

        public FriendChatClient FriendChatClient
        {
            get { return _friendChatClient; }
        }

        public ChatMessageStore ChatMessageStore
        {
            get { return _chatMessageStore; }
        }

        public MatchInvitationClient MatchInvitationClient
        {
            get { return _matchInvitationClient; }
        }

        public MatchPlayClient MatchPlayClient
        {
            get { return _matchPlayClient; }
        }

        public PlayerProfileClient PlayerProfileClient
        {
            get { return _playerProfileClient; }
        }

        public PlayerReportClient PlayerReportClient
        {
            get { return _playerReportClient; }
        }

        public AccountRegistrationClient AccountRegistrationClient
        {
            get { return _accountRegistrationClient; }
        }

        public PlayerBlockingClient PlayerBlockingClient
        {
            get { return _playerBlockingClient; }
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            _logger = ApplicationLogging.CreateLogger<App>();
            DispatcherUnhandledException += App_DispatcherUnhandledException;
            TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            LanguageManager.ApplyCulture(LanguageManager.DefaultCulture);
            CreateSessionClient();
            CreateFriendListClient();
            CreateFriendRequestsClient();
            CreateFriendChatClient();
            CreateMatchInvitationClient();
            CreateMatchPlayClient();
            CreatePlayerProfileClient();
            CreatePlayerReportClient();
            CreateAccountRegistrationClient();
            CreatePlayerBlockingClient();
            base.OnStartup(e);
            _logger.LogInformation(
                "The application started.");
        }

        protected override void OnExit(ExitEventArgs e)
        {
            ApplicationLogging.Shutdown();
            base.OnExit(e);
        }

        private void CreateSessionClient()
        {
            _sessionCallback = new GameClientCallback(Dispatcher);
            _sessionClient = new PlayerSessionClient(
                _sessionCallback,
                ApplicationLogging.CreateLogger<PlayerSessionClient>());
        }

        private void CreateFriendListClient()
        {
            _friendListClient = new FriendListClient(ApplicationLogging.CreateLogger<FriendListClient>());
        }

        private void CreateFriendRequestsClient()
        {
            _friendRequestsClient = new FriendRequestsClient(ApplicationLogging.CreateLogger<FriendRequestsClient>());
        }

        private void CreateFriendChatClient()
        {
            _friendChatClient = new FriendChatClient(ApplicationLogging.CreateLogger<FriendChatClient>());
            _chatMessageStore = new ChatMessageStore();
            _sessionCallback.ChatMessageArrived += SessionCallback_ChatMessageArrived;
        }

        private void CreateMatchInvitationClient()
        {
            _matchInvitationClient = new MatchInvitationClient(
                ApplicationLogging.CreateLogger<MatchInvitationClient>());
        }

        private void CreateMatchPlayClient()
        {
            _matchPlayClient = new MatchPlayClient(
                ApplicationLogging.CreateLogger<MatchPlayClient>());
        }

        private void CreatePlayerProfileClient()
        {
            _playerProfileClient = new PlayerProfileClient(
                ApplicationLogging.CreateLogger<PlayerProfileClient>());
        }

        private void CreatePlayerReportClient()
        {
            _playerReportClient = new PlayerReportClient(
                ApplicationLogging.CreateLogger<PlayerReportClient>());
        }

        private void CreateAccountRegistrationClient()
        {
            _accountRegistrationClient = new AccountRegistrationClient(
                ApplicationLogging.CreateLogger<AccountRegistrationClient>());
        }

        private void CreatePlayerBlockingClient()
        {
            _playerBlockingClient = new PlayerBlockingClient(
                ApplicationLogging.CreateLogger<PlayerBlockingClient>());
        }

        private void SessionCallback_ChatMessageArrived(object sender, ChatMessageReceivedEventArgs e)
        {
            _chatMessageStore.Add(e.Message.Sender.AccountId, e.Message);
        }

        private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            _logger.LogCritical(
                e.Exception,
                "An unhandled exception occurred in the user interface. The application will close.");
            MessageDialog.ShowError(MainWindow, Lang.Application_UnexpectedErrorMessage);
            e.Handled = true;
            Shutdown();
        }

        private void TaskScheduler_UnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
        {
            _logger.LogError(
                e.Exception,
                "A task failed and its exception was never observed.");
            e.SetObserved();
        }

        private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Exception exception = e.ExceptionObject as Exception;
            _logger.LogCritical(
                exception,
                "An unhandled exception occurred outside the user interface thread.");
            ApplicationLogging.Shutdown();
        }
    }
}