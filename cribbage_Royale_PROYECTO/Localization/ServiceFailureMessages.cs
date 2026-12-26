using cribbage_Royale_PROYECTO.Properties.Langs;
using cribbage_Royale_PROYECTO.ServiceAccess;

namespace cribbage_Royale_PROYECTO.Localization
{
    public static class ServiceFailureMessages
    {
        public static string Resolve(ServiceFailureReason reason)
        {
            string message;

            switch (reason)
            {
                case ServiceFailureReason.ServerUnavailable:
                    message = Lang.Service_ServerUnavailableMessage;
                    break;
                case ServiceFailureReason.Timeout:
                    message = Lang.Service_TimeoutMessage;
                    break;
                case ServiceFailureReason.DatabaseUnavailable:
                    message = Lang.Service_DatabaseUnavailableMessage;
                    break;
                case ServiceFailureReason.SessionRejected:
                    message = Lang.Service_SessionRejectedMessage;
                    break;
                default:
                    message = Lang.Service_UnexpectedErrorMessage;
                    break;
            }

            return message;
        }
    }
}
