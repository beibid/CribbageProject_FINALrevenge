using CribbageRoyale.Contracts.FaultContracts;
using cribbage_Royale_PROYECTO.Properties.Langs;
using cribbage_Royale_PROYECTO.ServiceAccess;

namespace cribbage_Royale_PROYECTO.Localization
{
    public static class RegistrationMessages
    {
        public static string Resolve(RegistrationResult result)
        {
            string message = ServiceFailureMessages.Resolve(result.Reason);

            if (result.Reason == ServiceFailureReason.RequestRejected)
            {
                message = ResolveRejection(result.Failure);
            }

            return message;
        }

        private static string ResolveRejection(RegistrationFailure? failure)
        {
            string message;

            switch (failure)
            {
                case RegistrationFailure.InvalidUserName:
                    message = Lang.Register_InvalidUsernameMessage;
                    break;
                case RegistrationFailure.InvalidEmail:
                    message = Lang.Register_InvalidEmailMessage;
                    break;
                case RegistrationFailure.InvalidPassword:
                    message = Lang.Register_InvalidPasswordMessage;
                    break;
                case RegistrationFailure.UserNameTaken:
                    message = Lang.Register_UsernameAlreadyTakenMessage;
                    break;
                case RegistrationFailure.EmailTaken:
                    message = Lang.Register_EmailAlreadyRegisteredMessage;
                    break;
                case RegistrationFailure.PendingVerification:
                    message = Lang.AwaitingVerification_AccountAlreadyPending;
                    break;
                case RegistrationFailure.InvalidCode:
                    message = Lang.VerifyAccount_InvalidCodeMessage;
                    break;
                case RegistrationFailure.ExpiredCode:
                    message = Lang.VerifyAccount_ExpiredCodeMessage;
                    break;
                case RegistrationFailure.AlreadyVerified:
                    message = Lang.VerifyAccount_AlreadyVerifiedMessage;
                    break;
                default:
                    message = Lang.Service_UnexpectedErrorMessage;
                    break;
            }

            return message;
        }
    }
}
