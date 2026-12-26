using CribbageRoyale.Contracts.FaultContracts;
using cribbage_Royale_PROYECTO.Properties.Langs;
using cribbage_Royale_PROYECTO.ServiceAccess;

namespace cribbage_Royale_PROYECTO.Localization
{
    public static class ReportMessages
    {
        public static string Resolve(ReportResult result)
        {
            string message = ServiceFailureMessages.Resolve(result.Reason);

            if (result.Reason == ServiceFailureReason.RequestRejected)
            {
                message = ResolveRejection(result.Failure);
            }

            return message;
        }

        private static string ResolveRejection(ReportFailure? failure)
        {
            string message;

            switch (failure)
            {
                case ReportFailure.InvalidReason:
                    message = Lang.ReportPlayer_MissingReasonMessage;
                    break;
                case ReportFailure.CommentTooLong:
                    message = Lang.ReportPlayer_CommentTooLongMessage;
                    break;
                default:
                    message = Lang.ReportPlayer_PlayerUnavailableMessage;
                    break;
            }

            return message;
        }
    }
}
