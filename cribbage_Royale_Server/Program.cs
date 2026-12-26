using System;
using System.Collections.Generic;
using System.ServiceModel;
using System.Threading.Tasks;
using cribbage_Royale_DataAccess.DataAccess;
using cribbage_Royale_Server.Hosting;
using CribbageRoyale.Server.Connections;
using CribbageRoyale.Server.Logging;
using CribbageRoyale.Server.Mail;
using CribbageRoyale.Server.Matches;
using CribbageRoyale.Server.Projection;
using CribbageRoyale.Server.Registration;
using CribbageRoyale.Server.Services;
using CribbageRoyale.Server.Sessions;
using CribbageRoyale.Server.Timing;
using Microsoft.Extensions.Logging;

namespace CribbageRoyale.Server
{
    public class Program
    {
        private const string ServiceStartedMessage = "Server started. Press Enter to stop it.";

        private const string PortInUseMessage =
            "The port is already in use. Close the other instance of the server and try again.";

        private const string StartFailureMessage =
            "The server could not start. Check the service configuration and try again.";

        private const int SessionLifetimeHours = 10;

        private static SessionServices _sessionServices;
        private static FriendListServices _friendListServices;
        private static FriendRequestsServices _friendRequestsServices;
        private static FriendChatServices _friendChatServices;
        private static MatchInvitationServices _matchInvitationServices;
        private static MatchPlayServices _matchPlayServices;
        private static MatchInvitationRegistry _invitationRegistry;
        private static MatchRoomRegistry _matchRooms;
        private static FriendPresenceNotifier _presenceNotifier;
        private static IVerificationCodeLimiter _codeLimiter;

        private Program()
        {
        }

        public static void Main()
        {
            ApplicationLogging.Initialize();
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;
            StartServices();
            ApplicationLogging.Shutdown();
        }

        private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            ILogger logger = ApplicationLogging.CreateLogger<Program>();
            logger.LogCritical(
                e.ExceptionObject as Exception,
                "An unhandled exception stopped the server.");
            ApplicationLogging.Shutdown();
        }

        private static void TaskScheduler_UnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
        {
            ILogger logger = ApplicationLogging.CreateLogger<Program>();
            logger.LogError(
                e.Exception,
                "A background task failed and its exception was never observed.");
            e.SetObserved();
        }

        private static void StartServices()
        {
            ILogger logger = ApplicationLogging.CreateLogger<Program>();
            List<ServiceHost> hosts = new List<ServiceHost>();

            try
            {
                hosts.AddRange(CreateHosts());
                WatchDisconnections(_sessionServices);
                OpenHosts(hosts);
                logger.LogInformation(
                    "The server started.");
                Console.WriteLine(ServiceStartedMessage);
                Console.ReadLine();
                CloseHosts(hosts);
                logger.LogInformation(
                    "The server stopped.");
            }
            catch (AddressAlreadyInUseException addressAlreadyInUseException)
            {
                logger.LogCritical(addressAlreadyInUseException, PortInUseMessage);
                StopAfterFailure(hosts, PortInUseMessage);
            }
            catch (InvalidOperationException invalidOperationException)
            {
                logger.LogCritical(invalidOperationException, StartFailureMessage);
                StopAfterFailure(hosts, StartFailureMessage);
            }
            catch (CommunicationException communicationException)
            {
                logger.LogCritical(communicationException, StartFailureMessage);
                StopAfterFailure(hosts, StartFailureMessage);
            }
            catch (TimeoutException timeoutException)
            {
                logger.LogCritical(timeoutException, StartFailureMessage);
                StopAfterFailure(hosts, StartFailureMessage);
            }
        }

        private static List<ServiceHost> CreateHosts()
        {
            List<ServiceHost> hosts = new List<ServiceHost>();
            hosts.Add(CreateStatisticsHost());
            hosts.Add(CreateSessionHost());
            hosts.Add(CreateFriendListHost());
            hosts.Add(CreateFriendRequestsHost());
            hosts.Add(CreateFriendChatHost());
            hosts.Add(CreateMatchInvitationHost());
            hosts.Add(CreateMatchPlayHost());
            hosts.Add(CreatePlayerProfileHost());
            hosts.Add(CreatePlayerReportHost());
            hosts.Add(CreateAccountRegistrationHost());
            hosts.Add(CreatePlayerBlockingHost());

            ServiceErrorHandler errorHandler =
                new ServiceErrorHandler(ApplicationLogging.CreateLogger<ServiceErrorHandler>());

            foreach (ServiceHost host in hosts)
            {
                host.Description.Behaviors.Add(errorHandler);
            }

            return hosts;
        }

        private static void OpenHosts(List<ServiceHost> hosts)
        {
            foreach (ServiceHost host in hosts)
            {
                host.Open();
            }
        }

        private static void CloseHosts(List<ServiceHost> hosts)
        {
            foreach (ServiceHost host in hosts)
            {
                host.Close();
            }
        }

        private static void StopAfterFailure(List<ServiceHost> hosts, string message)
        {
            foreach (ServiceHost host in hosts)
            {
                host.Abort();
            }

            Console.WriteLine(message);
            Console.ReadLine();
        }

        private static ServiceHost CreateStatisticsHost()
        {
            ServiceHost host = new ServiceHost(typeof(StatisticsService));
            host.Description.Behaviors.Add(new InstanceProviderBehavior(() => CreateStatisticsService()));

            return host;
        }

        private static ServiceHost CreateSessionHost()
        {
            _sessionServices = CreateSessionServices();
            ServiceHost host = new ServiceHost(typeof(PlayerSessionService));
            host.Description.Behaviors.Add(new InstanceProviderBehavior(() => CreateSessionService()));

            return host;
        }

        private static ServiceHost CreateFriendListHost()
        {
            _friendListServices = CreateFriendListServices(_sessionServices);
            ServiceHost host = new ServiceHost(typeof(FriendListService));
            host.Description.Behaviors.Add(new InstanceProviderBehavior(() => CreateFriendListService()));

            return host;
        }

        private static ServiceHost CreateFriendRequestsHost()
        {
            _friendRequestsServices = CreateFriendRequestsServices(_sessionServices);
            ServiceHost host = new ServiceHost(typeof(FriendRequestsService));
            host.Description.Behaviors.Add(new InstanceProviderBehavior(() => CreateFriendRequestsService()));

            return host;
        }

        private static ServiceHost CreateFriendChatHost()
        {
            _friendChatServices = CreateFriendChatServices(_sessionServices);
            ServiceHost host = new ServiceHost(typeof(FriendChatService));
            host.Description.Behaviors.Add(new InstanceProviderBehavior(() => CreateFriendChatService()));

            return host;
        }

        private static ServiceHost CreateMatchInvitationHost()
        {
            _matchInvitationServices = CreateMatchInvitationServices(_sessionServices);
            ServiceHost host = new ServiceHost(typeof(MatchInvitationService));
            host.Description.Behaviors.Add(new InstanceProviderBehavior(() => CreateMatchInvitationService()));

            return host;
        }

        private static ServiceHost CreateMatchPlayHost()
        {
            _matchPlayServices = CreateMatchPlayServices(_sessionServices);
            ServiceHost host = new ServiceHost(typeof(MatchPlayService));
            host.Description.Behaviors.Add(new InstanceProviderBehavior(() => CreateMatchPlayService()));

            return host;
        }

        private static ServiceHost CreatePlayerProfileHost()
        {
            ServiceHost host = new ServiceHost(typeof(PlayerProfileService));
            host.Description.Behaviors.Add(new InstanceProviderBehavior(() => CreatePlayerProfileService()));

            return host;
        }

        private static ServiceHost CreatePlayerBlockingHost()
        {
            ServiceHost host = new ServiceHost(typeof(PlayerBlockingService));
            host.Description.Behaviors.Add(new InstanceProviderBehavior(() => CreatePlayerBlockingService()));

            return host;
        }

        private static ServiceHost CreatePlayerReportHost()
        {
            ServiceHost host = new ServiceHost(typeof(PlayerReportService));
            host.Description.Behaviors.Add(new InstanceProviderBehavior(() => CreatePlayerReportService()));

            return host;
        }

        private static ServiceHost CreateAccountRegistrationHost()
        {
            _codeLimiter = new VerificationCodeLimiter(new SystemClock());
            ServiceHost host = new ServiceHost(typeof(AccountRegistrationService));
            host.Description.Behaviors.Add(new InstanceProviderBehavior(() => CreateAccountRegistrationService()));

            return host;
        }

        private static SessionServices CreateSessionServices()
        {
            SessionLifetime sessionLifetime = new SessionLifetime(TimeSpan.FromHours(SessionLifetimeHours));

            SessionServices services = new SessionServices();
            services.Authenticator = new Authenticator(
            new UserRepository(),
            ApplicationLogging.CreateLogger<Authenticator>());
            services.SessionTokens = new SessionTokenStore(new GuestAccountIds(), sessionLifetime);
            services.SessionLifetime = sessionLifetime;
            services.PlayerChannel = new PlayerChannel(ApplicationLogging.CreateLogger<PlayerChannel>());
            services.LogInGate = new LogInGate();

            return services;
        }

        private static FriendListServices CreateFriendListServices(SessionServices sessionServices)
        {
            FriendshipRepository friendshipRepository = new FriendshipRepository();

            _presenceNotifier = new FriendPresenceNotifier(
                friendshipRepository,
                new StateProjection(sessionServices.PlayerChannel),
                ApplicationLogging.CreateLogger<FriendPresenceNotifier>());
            _presenceNotifier.Attach(sessionServices.PlayerChannel);

            FriendListServices services = new FriendListServices();
            services.CallerSession = new CallerSession(sessionServices.SessionTokens);
            services.FriendshipRepository = friendshipRepository;
            services.PlayerChannel = sessionServices.PlayerChannel;

            return services;
        }

        private static FriendRequestsServices CreateFriendRequestsServices(SessionServices sessionServices)
        {
            FriendRequestsServices services = new FriendRequestsServices();
            services.CallerSession = new CallerSession(sessionServices.SessionTokens);
            services.FriendshipRepository = new FriendshipRepository();
            services.PlayerChannel = sessionServices.PlayerChannel;
            services.StateProjection = new StateProjection(sessionServices.PlayerChannel);

            return services;
        }

        private static FriendChatServices CreateFriendChatServices(SessionServices sessionServices)
        {
            FriendChatServices services = new FriendChatServices();
            services.CallerSession = new CallerSession(sessionServices.SessionTokens);
            services.FriendshipRepository = new FriendshipRepository();
            services.PlayerChannel = sessionServices.PlayerChannel;
            services.StateProjection = new StateProjection(sessionServices.PlayerChannel);

            return services;
        }

        private static MatchInvitationServices CreateMatchInvitationServices(SessionServices sessionServices)
        {
            _invitationRegistry = new MatchInvitationRegistry();
            _matchRooms = new MatchRoomRegistry();

            MatchInvitationServices services = new MatchInvitationServices();
            services.CallerSession = new CallerSession(sessionServices.SessionTokens);
            services.FriendshipRepository = new FriendshipRepository();
            services.PlayerChannel = sessionServices.PlayerChannel;
            services.StateProjection = new StateProjection(sessionServices.PlayerChannel);
            services.InvitationRegistry = _invitationRegistry;
            services.MatchRooms = _matchRooms;

            return services;
        }

        private static MatchPlayServices CreateMatchPlayServices(SessionServices sessionServices)
        {
            MatchPlayServices services = new MatchPlayServices();
            services.CallerSession = new CallerSession(sessionServices.SessionTokens);
            services.PlayerChannel = sessionServices.PlayerChannel;
            services.StateProjection = new StateProjection(sessionServices.PlayerChannel);
            services.MatchRooms = _matchRooms;

            return services;
        }

        private static void WatchDisconnections(SessionServices sessionServices)
        {
            MatchWatcherServices services = new MatchWatcherServices();
            services.PlayerChannel = sessionServices.PlayerChannel;
            services.StateProjection = new StateProjection(sessionServices.PlayerChannel);
            services.Logger = ApplicationLogging.CreateLogger<MatchDisconnectionWatcher>();

            MatchDisconnectionWatcher watcher = new MatchDisconnectionWatcher(
                _invitationRegistry,
                _matchRooms,
                services);

            watcher.Watch();
        }

        private static StatisticsService CreateStatisticsService()
        {
            return new StatisticsService(
                new ScoreboardRepository(),
                new ScoreboardProjection(),
                ApplicationLogging.CreateLogger<StatisticsService>());
        }

        private static PlayerSessionService CreateSessionService()
        {
            return new PlayerSessionService(
                _sessionServices,
                ApplicationLogging.CreateLogger<PlayerSessionService>());
        }

        private static FriendListService CreateFriendListService()
        {
            return new FriendListService(
                _friendListServices,
                ApplicationLogging.CreateLogger<FriendListService>());
        }

        private static FriendRequestsService CreateFriendRequestsService()
        {
            return new FriendRequestsService(
                _friendRequestsServices,
                ApplicationLogging.CreateLogger<FriendRequestsService>());
        }

        private static FriendChatService CreateFriendChatService()
        {
            return new FriendChatService(
                _friendChatServices,
                ApplicationLogging.CreateLogger<FriendChatService>());
        }

        private static MatchInvitationService CreateMatchInvitationService()
        {
            return new MatchInvitationService(
                _matchInvitationServices,
                ApplicationLogging.CreateLogger<MatchInvitationService>());
        }

        private static MatchPlayService CreateMatchPlayService()
        {
            return new MatchPlayService(
                _matchPlayServices,
                ApplicationLogging.CreateLogger<MatchPlayService>());
        }

        private static PlayerProfileService CreatePlayerProfileService()
        {
            return new PlayerProfileService(
                new CallerSession(_sessionServices.SessionTokens),
                new UserRepository(),
                new PlayerProfileRepository(),
                new FriendshipRepository(),
                _presenceNotifier,
                ApplicationLogging.CreateLogger<PlayerProfileService>());
        }

        private static PlayerReportService CreatePlayerReportService()
        {
            return new PlayerReportService(
                new CallerSession(_sessionServices.SessionTokens),
                new ReportRepository(),
                new PlayerProfileRepository(),
                ApplicationLogging.CreateLogger<PlayerReportService>());
        }

        private static PlayerBlockingService CreatePlayerBlockingService()
        {
            return new PlayerBlockingService(
                new CallerSession(_sessionServices.SessionTokens),
                new BlockRepository(),
                new PlayerProfileRepository(),
                ApplicationLogging.CreateLogger<PlayerBlockingService>());
        }

        private static AccountRegistrationService CreateAccountRegistrationService()
        {
            return new AccountRegistrationService(
                new UserRepository(),
                new VerificationCodeRepository(),
                new VerificationEmailSender(ApplicationLogging.CreateLogger<VerificationEmailSender>()),
                _codeLimiter,
                ApplicationLogging.CreateLogger<AccountRegistrationService>());
        }
    }
}