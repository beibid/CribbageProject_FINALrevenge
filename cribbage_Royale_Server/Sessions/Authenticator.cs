using System;
using cribbage_Royale_DataAccess.DataAccess;
using Microsoft.Extensions.Logging;

namespace CribbageRoyale.Server.Sessions
{
    public class Authenticator : IAuthenticator
    {
        private readonly IUserRepository _userRepository;
        private readonly ILogger _logger;

        public Authenticator(IUserRepository userRepository, ILogger logger)
        {
            _userRepository = userRepository;
            _logger = logger;
        }

        public bool TryVerifyCredentials(string userNameOrEmail, string password, out UserCredentials credentials)
        {
            UserCredentials storedCredentials = _userRepository.FindCredentials(userNameOrEmail);
            bool verified = false;

            if (storedCredentials != null && !IsLocked(storedCredentials))
            {
                verified = VerifyPassword(storedCredentials, password);
            }

            credentials = null;

            if (verified)
            {
                credentials = storedCredentials;
            }

            return verified;
        }

        private bool IsLocked(UserCredentials credentials)
        {
            bool locked = false;

            if (credentials.LockoutEndDate.HasValue && credentials.LockoutEndDate.Value > DateTime.Now)
            {
                locked = true;
            }

            return locked;
        }

        private bool VerifyPassword(UserCredentials credentials, string password)
        {
            bool verified = IsPasswordCorrect(credentials, password);

            if (verified)
            {
                _userRepository.RegisterSuccessfulAccess(credentials.AccountId);
            }
            else
            {
                _userRepository.RegisterFailedAttempt(credentials.AccountId);
            }

            return verified;
        }

        private bool IsPasswordCorrect(UserCredentials credentials, string password)
        {
            bool isCorrect = false;

            if (!string.IsNullOrEmpty(password) && !string.IsNullOrWhiteSpace(credentials.PasswordHash))
            {
                isCorrect = VerifyHash(credentials, password);
            }

            return isCorrect;
        }

        private bool VerifyHash(UserCredentials credentials, string password)
        {
            bool isCorrect = false;

            try
            {
                isCorrect = BCrypt.Net.BCrypt.Verify(password, credentials.PasswordHash);
            }
            catch (BCrypt.Net.SaltParseException saltParseException)
            {
                _logger.LogWarning(
                    saltParseException,
                    "The stored password hash of account {AccountId} could not be read.",
                    credentials.AccountId);
            }

            return isCorrect;
        }
    }
}