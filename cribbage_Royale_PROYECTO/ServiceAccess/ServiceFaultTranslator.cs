using CribbageRoyale.Contracts.FaultContracts;

namespace cribbage_Royale_PROYECTO.ServiceAccess
{
    public static class ServiceFaultTranslator
    {
        public static ServiceFailureReason ResolveReason(ServiceFault fault)
        {
            ServiceFailureReason reason = ServiceFailureReason.ServerError;

            if (fault != null && fault.Code == ServiceFaultCode.DataAccessFailure)
            {
                reason = ServiceFailureReason.DatabaseUnavailable;
            }

            return reason;
        }
    }
}
