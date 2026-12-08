using System.ServiceModel;
using System.Text.RegularExpressions;
using cribbage_Royale_DataAccess.DataAccess;
using cribbage_Royale_DataAccess.Models;
using CribbageRoyale.Contracts.FaultContracts;
using CribbageRoyale.Contracts.ServiceContracts;
using CribbageRoyale.Exceptions;
using CribbageRoyale.Server.Faults;
using CribbageRoyale.Server.Mail;
using CribbageRoyale.Server.Registration;
using Microsoft.Extensions.Logging;

namespace CribbageRoyale.Server.Services
{
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.PerCall)]
    public class AccountRegistrationService : IAccountRegistration
    {
        private const string UserNamePattern = @"^[A-Za-z0-9_]{3,16}$";
        private const string EmailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
        private const string PasswordPattern = @"^(?=.*[A-Za-z])(?=.*\d).{8,64}$";
        private const string CodePattern = @"^\d{6}$";
        private const int MaximumEmailLength = 254;
        private const int UnknownAccountId = 0;
        private const string CodeQueryFailureMessage =
            "The verification code could not be processed. CorrelationId: {CorrelationId}.";

        private readonly IUserRepository _userRepository;
        private readonly IVerificationCodeRepository _codeRepository;
        private readonly IVerificationEmailSender _emailSender;
        private readonly IVerificationCodeLimiter _codeLimiter;
        private readonly ILogger _logger;

        public AccountRegistrationService(
            IUserRepository userRepository,
            IVerificationCodeRepository codeRepository,
            IVerificationEmailSender emailSender,
            IVerificationCodeLimiter codeLimiter,
            ILogger logger)
        {
            _userRepository = userRepository;
            _codeRepository = codeRepository;
            _emailSender = emailSender;
            _codeLimiter = codeLimiter;
            _logger = logger;
        }

        public bool RegisterAccount(string userName, string email, string password, string languageCode)
        {
            EnsureMatches(userName, UserNamePattern, RegistrationFailure.InvalidUserName);
            EnsureEmailIsValid(email);
            EnsureMatches(password, PasswordPattern, RegistrationFailure.InvalidPassword);
            bool wasSent;

            try
            {
                EnsureAccountWasCreated(_userRepository.RegisterAccount(userName, email, password));
                wasSent = SendNewCode(_userRepository.GetUserId(email), email, languageCode);
            }
            catch (DataAccessException dataAccessException)
            {
                throw BuildServiceFault(
                    dataAccessException,
                    "The account could not be registered. CorrelationId: {CorrelationId}.");
            }

            return wasSent;
        }

        public void VerifyAccount(string email, string code)
        {
            EnsureEmailIsValid(email);
            EnsureMatches(code, CodePattern, RegistrationFailure.InvalidCode);

            try
            {
                int accountId = _userRepository.GetUserId(email);
                EnsureAccountAwaitsVerification(_userRepository.GetAccountStatus(accountId));
                CodeValidationOutcome outcome = _codeRepository.ValidateAccountCode(email, code);
                RecordCodeOutcome(accountId, VerificationCodeRepository.AccountVerificationPurpose, outcome);
                EnsureCodeWasAccepted(outcome);
            }
            catch (DataAccessException dataAccessException)
            {
                throw BuildServiceFault(dataAccessException, CodeQueryFailureMessage);
            }
        }

        public bool ResendVerificationCode(string email, string languageCode)
        {
            EnsureEmailIsValid(email);
            bool wasSent = true;

            try
            {
                int accountId = _userRepository.GetUserId(email);
                string status = _userRepository.GetAccountStatus(accountId);
                EnsureAccountIsNotVerified(status);

                if (status == AccountStatus.PendingVerification)
                {
                    wasSent = SendNewCode(accountId, email, languageCode);
                }
                else
                {
                    _logger.LogInformation("A verification code was requested for an account that is not pending verification.");
                }
            }
            catch (DataAccessException dataAccessException)
            {
                throw BuildServiceFault(dataAccessException, CodeQueryFailureMessage);
            }

            return wasSent;
        }

        public void RequestPasswordReset(string email, string languageCode)
        {
            EnsureEmailIsValid(email);

            try
            {
                int accountId = _userRepository.GetUserId(email);

                if (_userRepository.GetAccountStatus(accountId) == AccountStatus.Verified)
                {
                    SendPasswordResetCode(accountId, email, languageCode);
                }
                else
                {
                    _logger.LogInformation("A password reset was requested for an email without a verified account.");
                }
            }
            catch (DataAccessException dataAccessException)
            {
                throw BuildServiceFault(
                    dataAccessException,
                    "The password reset code could not be created. CorrelationId: {CorrelationId}.");
            }
        }

        public void ResetPassword(string email, string code, string newPassword)
        {
            EnsureEmailIsValid(email);
            EnsureMatches(code, CodePattern, RegistrationFailure.InvalidCode);
            EnsureMatches(newPassword, PasswordPattern, RegistrationFailure.InvalidPassword);

            try
            {
                int accountId = _userRepository.GetUserId(email);
                CodeValidationOutcome outcome = _codeRepository.ResetPassword(email, code, newPassword);

                if (accountId != UnknownAccountId)
                {
                    RecordCodeOutcome(accountId, VerificationCodeRepository.PasswordResetPurpose, outcome);
                }

                EnsureCodeWasAccepted(outcome);
            }
            catch (DataAccessException dataAccessException)
            {
                throw BuildServiceFault(
                    dataAccessException,
                    "The password could not be reset. CorrelationId: {CorrelationId}.");
            }

            _logger.LogInformation("A password was reset with a password reset code.");
        }

        private void SendPasswordResetCode(int accountId, string email, string languageCode)
        {
            if (_codeLimiter.RegisterCodeRequest(accountId, VerificationCodeRepository.PasswordResetPurpose))
            {
                string code = _codeRepository.CreateCode(
                    accountId,
                    VerificationCodeRepository.PasswordResetPurpose,
                    email);

                if (!_emailSender.SendPasswordResetCode(email, code, languageCode))
                {
                    _logger.LogWarning(
                        "The password reset email could not be sent. AccountId: {AccountId}.",
                        accountId);
                }
            }
            else
            {
                LogEarlyCodeRequest(accountId);
            }
        }

        private bool SendNewCode(int accountId, string email, string languageCode)
        {
            bool wasSent = true;

            if (_codeLimiter.RegisterCodeRequest(accountId, VerificationCodeRepository.AccountVerificationPurpose))
            {
                string code = _codeRepository.CreateCode(
                    accountId,
                    VerificationCodeRepository.AccountVerificationPurpose,
                    email);
                wasSent = _emailSender.SendVerificationCode(email, code, languageCode);
            }
            else
            {
                LogEarlyCodeRequest(accountId);
            }

            return wasSent;
        }

        private void LogEarlyCodeRequest(int accountId)
        {
            _logger.LogInformation(
                "A code was requested before the waiting time ended, so none was sent. AccountId: {AccountId}.",
                accountId);
        }

        private void RecordCodeOutcome(int accountId, string purpose, CodeValidationOutcome outcome)
        {
            if (outcome == CodeValidationOutcome.Valid)
            {
                _codeLimiter.ClearFailedAttempts(accountId, purpose);
            }
            else if (outcome == CodeValidationOutcome.InvalidCode)
            {
                RecordFailedAttempt(accountId, purpose);
            }
        }

        private void RecordFailedAttempt(int accountId, string purpose)
        {
            if (_codeLimiter.RegisterFailedAttempt(accountId, purpose))
            {
                _codeRepository.DiscardUnusedCodes(accountId, purpose);
                _logger.LogWarning(
                    "The unused codes were discarded after too many failed attempts. AccountId: {AccountId}.",
                    accountId);
            }
        }

        private void EnsureMatches(string value, string pattern, RegistrationFailure failure)
        {
            if (value == null || !Regex.IsMatch(value, pattern))
            {
                throw BuildRegistrationFault(failure);
            }
        }

        private void EnsureEmailIsValid(string email)
        {
            EnsureMatches(email, EmailPattern, RegistrationFailure.InvalidEmail);

            if (email.Length > MaximumEmailLength)
            {
                throw BuildRegistrationFault(RegistrationFailure.InvalidEmail);
            }
        }

        private void EnsureAccountWasCreated(RegistrationOutcome outcome)
        {
            if (outcome == RegistrationOutcome.UsernameAlreadyTaken)
            {
                throw BuildRegistrationFault(RegistrationFailure.UserNameTaken);
            }

            if (outcome == RegistrationOutcome.EmailAlreadyRegistered)
            {
                throw BuildRegistrationFault(RegistrationFailure.EmailTaken);
            }

            if (outcome == RegistrationOutcome.EmailPendingVerification)
            {
                throw BuildRegistrationFault(RegistrationFailure.PendingVerification);
            }
        }

        private void EnsureCodeWasAccepted(CodeValidationOutcome outcome)
        {
            if (outcome == CodeValidationOutcome.InvalidCode)
            {
                throw BuildRegistrationFault(RegistrationFailure.InvalidCode);
            }

            if (outcome == CodeValidationOutcome.ExpiredCode)
            {
                throw BuildRegistrationFault(RegistrationFailure.ExpiredCode);
            }

            if (outcome == CodeValidationOutcome.AccountAlreadyVerified)
            {
                throw BuildRegistrationFault(RegistrationFailure.AlreadyVerified);
            }
        }

        private void EnsureAccountAwaitsVerification(string status)
        {
            EnsureAccountIsNotVerified(status);

            if (status != AccountStatus.PendingVerification)
            {
                throw BuildRegistrationFault(RegistrationFailure.InvalidCode);
            }
        }

        private void EnsureAccountIsNotVerified(string status)
        {
            if (status == AccountStatus.Verified)
            {
                throw BuildRegistrationFault(RegistrationFailure.AlreadyVerified);
            }
        }

        private FaultException<RegistrationFault> BuildRegistrationFault(RegistrationFailure reason)
        {
            RegistrationFault fault = new RegistrationFault();
            fault.Reason = reason;

            _logger.LogInformation(
                "A registration operation was rejected. Reason: {Reason}.",
                reason);

            return new FaultException<RegistrationFault>(fault, reason.ToString());
        }

        private FaultException<ServiceFault> BuildServiceFault(DataAccessException dataAccessException, string message)
        {
            FaultException<ServiceFault> faultException =
                ServiceFaultBuilder.Build(ServiceFaultCode.DataAccessFailure);

            _logger.LogError(dataAccessException, message, faultException.Detail.CorrelationId);

            return faultException;
        }
    }
}
