using System;
using System.Collections.Generic;
using System.Configuration;
using System.ServiceModel;
using System.Threading.Tasks;
using CribbageRoyale.Contracts.DataContracts;
using CribbageRoyale.Contracts.FaultContracts;
using CribbageRoyale.Contracts.ServiceContracts;
using Microsoft.Extensions.Logging;

namespace cribbage_Royale_PROYECTO.ServiceAccess
{
    public class StatisticsServiceClient
    {
        private const string EndpointName = "StatisticsEndpoint";

        private readonly ILogger _logger;
        private readonly ChannelCloser _channelCloser;

        public StatisticsServiceClient(ILogger logger)
        {
            _logger = logger;
            _channelCloser = new ChannelCloser(logger);
        }

        public Task<ScoreboardResult> GetScoreboardAsync()
        {
            return Task.Run(() => RequestScoreboard());
        }

        private ScoreboardResult RequestScoreboard()
        {
            ScoreboardResult scoreboardResult;

            try
            {
                ChannelFactory<IStatistics> factory = new ChannelFactory<IStatistics>(EndpointName);
                scoreboardResult = CallScoreboard(factory);
            }
            catch (ConfigurationErrorsException configurationException)
            {
                scoreboardResult = BuildFailure(ServiceFailureReason.ServerUnavailable, configurationException);
            }
            catch (UriFormatException uriFormatException)
            {
                scoreboardResult = BuildFailure(ServiceFailureReason.ServerUnavailable, uriFormatException);
            }
            catch (InvalidOperationException invalidOperationException)
            {
                scoreboardResult = BuildFailure(ServiceFailureReason.ServerUnavailable, invalidOperationException);
            }

            return scoreboardResult;
        }

        private ScoreboardResult CallScoreboard(ChannelFactory<IStatistics> factory)
        {
            IStatistics channel = factory.CreateChannel();
            bool callSucceeded = false;
            ScoreboardResult scoreboardResult;

            try
            {
                List<ScoreboardEntry> entries = channel.GetScoreboard();
                scoreboardResult = new ScoreboardResult(true, ServiceFailureReason.None, entries);
                callSucceeded = true;
            }
            catch (FaultException<ServiceFault> faultException)
            {
                scoreboardResult = BuildServerFaultFailure(faultException);
            }
            catch (FaultException faultException)
            {
                scoreboardResult = BuildFailure(ServiceFailureReason.ServerError, faultException);
            }
            catch (EndpointNotFoundException endpointNotFoundException)
            {
                scoreboardResult = BuildFailure(ServiceFailureReason.ServerUnavailable, endpointNotFoundException);
            }
            catch (TimeoutException timeoutException)
            {
                scoreboardResult = BuildFailure(ServiceFailureReason.Timeout, timeoutException);
            }
            catch (CommunicationException communicationException)
            {
                scoreboardResult = BuildFailure(ServiceFailureReason.ServerUnavailable, communicationException);
            }

            _channelCloser.Release((ICommunicationObject)channel, callSucceeded);
            _channelCloser.Release(factory, callSucceeded);

            return scoreboardResult;
        }

        private ScoreboardResult BuildServerFaultFailure(FaultException<ServiceFault> faultException)
        {
            ServiceFailureReason reason = ServiceFaultTranslator.ResolveReason(faultException.Detail);

            _logger.LogError(
                faultException,
                "The server could not retrieve the scoreboard. Reason: {Reason}. CorrelationId: {CorrelationId}.",
                reason,
                faultException.Detail.CorrelationId);

            return new ScoreboardResult(false, reason, new List<ScoreboardEntry>());
        }

        private ScoreboardResult BuildFailure(ServiceFailureReason reason, Exception exception)
        {
            _logger.LogError(exception, "The scoreboard could not be retrieved. Reason: {Reason}.", reason);

            return new ScoreboardResult(false, reason, new List<ScoreboardEntry>());
        }
    }
}