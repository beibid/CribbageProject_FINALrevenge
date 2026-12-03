using System;
using System.Collections.ObjectModel;
using System.ServiceModel;
using System.ServiceModel.Channels;
using System.ServiceModel.Description;
using System.ServiceModel.Dispatcher;
using CribbageRoyale.Contracts.FaultContracts;
using CribbageRoyale.Server.Faults;
using Microsoft.Extensions.Logging;

namespace cribbage_Royale_Server.Hosting
{
    public class ServiceErrorHandler : IServiceBehavior, IErrorHandler
    {
        private readonly ILogger _logger;

        public ServiceErrorHandler(ILogger logger)
        {
            _logger = logger;
        }

        public bool HandleError(Exception error)
        {
            return true;
        }

        public void ProvideFault(Exception error, MessageVersion version, ref Message fault)
        {
            if (!(error is FaultException))
            {
                FaultException<ServiceFault> faultException =
                    ServiceFaultBuilder.Build(ServiceFaultCode.InternalFailure);

                _logger.LogError(
                    error,
                    "An unexpected error occurred in a service. CorrelationId: {CorrelationId}.",
                    faultException.Detail.CorrelationId);

                fault = Message.CreateMessage(version, faultException.CreateMessageFault(), faultException.Action);
            }
        }

        public void AddBindingParameters(ServiceDescription serviceDescription, ServiceHostBase serviceHostBase, Collection<ServiceEndpoint> endpoints, BindingParameterCollection bindingParameters)
        {
        }

        public void ApplyDispatchBehavior(ServiceDescription serviceDescription, ServiceHostBase serviceHostBase)
        {
            foreach (ChannelDispatcherBase dispatcherBase in serviceHostBase.ChannelDispatchers)
            {
                ChannelDispatcher channelDispatcher = dispatcherBase as ChannelDispatcher;

                if (channelDispatcher != null)
                {
                    channelDispatcher.ErrorHandlers.Add(this);
                }
            }
        }

        public void Validate(ServiceDescription serviceDescription, ServiceHostBase serviceHostBase)
        {
        }
    }
}