using System;
using System.ServiceModel;
using CribbageRoyale.Contracts.FaultContracts;
using CribbageRoyale.Exceptions;
using Microsoft.Extensions.Logging;

namespace CribbageRoyale.Server.Faults
{
    public static class ServiceFaultBuilder
    {
        public static FaultException<ServiceFault> Build(ServiceFaultCode code)
        {
            ServiceFault serviceFault = new ServiceFault();
            serviceFault.Code = code;
            serviceFault.CorrelationId = Guid.NewGuid().ToString("N");

            FaultException<ServiceFault> faultException =
                new FaultException<ServiceFault>(serviceFault, new FaultReason(code.ToString()));

            return faultException;
        }

        public static FaultException<ServiceFault> BuildDataAccessFault(
            ILogger logger,
            DataAccessException dataAccessException,
            string logMessageTemplate)
        {
            FaultException<ServiceFault> faultException = Build(ServiceFaultCode.DataAccessFailure);

            logger.LogCritical(dataAccessException, logMessageTemplate, faultException.Detail.CorrelationId);

            return faultException;
        }
    }
}
