using System.Threading.Tasks;
using CribbageRoyale.Contracts.FaultContracts;
using CribbageRoyale.Contracts.ServiceContracts;
using Microsoft.Extensions.Logging;

namespace cribbage_Royale_PROYECTO.ServiceAccess
{
    public class AccountRegistrationClient
    {
        private const string EndpointName = "AccountRegistrationEndpoint";

        private readonly BusinessServiceInvoker<IAccountRegistration, RegistrationFault, RegistrationFailure> _invoker;

        public AccountRegistrationClient(ILogger logger)
        {
            _invoker = new BusinessServiceInvoker<IAccountRegistration, RegistrationFault, RegistrationFailure>(
                EndpointName,
                fault => fault.Reason,
                logger);
        }

        public Task<RegistrationResult> RegisterAccountAsync(string userName, string email, string password, string languageCode)
        {
            return Task.Run(() => _invoker.Execute(
                string.Empty,
                channel => BuildSucceededResult(channel.RegisterAccount(userName, email, password, languageCode)),
                BuildFailedResult));
        }

        public Task<RegistrationResult> VerifyAccountAsync(string email, string code)
        {
            return Task.Run(() => _invoker.Execute(
                string.Empty,
                channel => VerifyAccount(channel, email, code),
                BuildFailedResult));
        }

        public Task<RegistrationResult> ResendVerificationCodeAsync(string email, string languageCode)
        {
            return Task.Run(() => _invoker.Execute(
                string.Empty,
                channel => BuildSucceededResult(channel.ResendVerificationCode(email, languageCode)),
                BuildFailedResult));
        }

        public Task<RegistrationResult> RequestPasswordResetAsync(string email, string languageCode)
        {
            return Task.Run(() => _invoker.Execute(
                string.Empty,
                channel => RequestPasswordReset(channel, email, languageCode),
                BuildFailedResult));
        }

        public Task<RegistrationResult> ResetPasswordAsync(string email, string code, string newPassword)
        {
            return Task.Run(() => _invoker.Execute(
                string.Empty,
                channel => ResetPassword(channel, email, code, newPassword),
                BuildFailedResult));
        }

        private RegistrationResult VerifyAccount(IAccountRegistration channel, string email, string code)
        {
            channel.VerifyAccount(email, code);

            return BuildSucceededResult(false);
        }

        private RegistrationResult RequestPasswordReset(IAccountRegistration channel, string email, string languageCode)
        {
            channel.RequestPasswordReset(email, languageCode);

            return BuildSucceededResult(false);
        }

        private RegistrationResult ResetPassword(IAccountRegistration channel, string email, string code, string newPassword)
        {
            channel.ResetPassword(email, code, newPassword);

            return BuildSucceededResult(false);
        }

        private RegistrationResult BuildSucceededResult(bool isCodeSent)
        {
            return new RegistrationResult(ServiceFailureReason.None, null, isCodeSent);
        }

        private RegistrationResult BuildFailedResult(ServiceFailureReason reason, RegistrationFailure? failure)
        {
            return new RegistrationResult(reason, failure, false);
        }
    }
}
