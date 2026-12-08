using CribbageRoyale.Contracts.FaultContracts;
using cribbage_Royale_PROYECTO.Properties.Langs;
using cribbage_Royale_PROYECTO.ServiceAccess;

namespace cribbage_Royale_PROYECTO.Localization
{
    public static class ProfileMessages
    {
        public static string Resolve(ProfileResult result)
        {
            return Resolve(result.Reason, result.Failure);
        }

        public static string Resolve(PublicProfileResult result)
        {
            return Resolve(result.Reason, result.Failure);
        }

        private static string Resolve(ServiceFailureReason reason, ProfileFailure? failure)
        {
            string message;

            if (reason == ServiceFailureReason.RequestRejected)
            {
                message = ResolveRejection(failure);
            }
            else
            {
                message = ResolveServiceFailure(reason);
            }

            return message;
        }

        private static string ResolveRejection(ProfileFailure? failure)
        {
            string message;

            switch (failure)
            {
                case ProfileFailure.InvalidDisplayName:
                    message = Lang.Profile_InvalidDisplayNameMessage;
                    break;
                case ProfileFailure.InvalidPassword:
                    message = Lang.Profile_InvalidPasswordMessage;
                    break;
                case ProfileFailure.WrongPassword:
                    message = Lang.Profile_WrongPasswordMessage;
                    break;
                case ProfileFailure.InvalidImage:
                    message = Lang.Profile_InvalidImageMessage;
                    break;
                case ProfileFailure.InvalidAccountId:
                case ProfileFailure.AccountUnavailable:
                    message = Lang.PublicProfile_PlayerUnavailableMessage;
                    break;
                default:
                    message = Lang.Application_UnexpectedErrorMessage;
                    break;
            }

            return message;
        }

        private static string ResolveServiceFailure(ServiceFailureReason reason)
        {
            string message = Lang.Application_UnexpectedErrorMessage;

            if (reason == ServiceFailureReason.ServerUnavailable || reason == ServiceFailureReason.Timeout)
            {
                message = Lang.Profile_ServerUnavailableMessage;
            }

            return message;
        }
    }
}