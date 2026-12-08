using System.ServiceModel;
using CribbageRoyale.Contracts.FaultContracts;

namespace CribbageRoyale.Contracts.ServiceContracts
{
    /// <summary>
    /// Registration and verification of new accounts. Does not require a session.
    /// </summary>
    [ServiceContract]
    public interface IAccountRegistration
    {
        /// <summary>
        /// Creates an account pending verification and sends a verification code to its email.
        /// </summary>
        /// <param name="userName">Username of 3 to 16 letters, digits or underscores.</param>
        /// <param name="email">Email of the account.</param>
        /// <param name="password">Password of 8 to 64 characters with at least one letter and one
        /// digit.</param>
        /// <param name="languageCode">Culture code of the email language, such as es-MX or en-US. Any
        /// other value uses English.</param>
        /// <returns>True if the verification email was sent; false if the account was created but the
        /// email could not be sent.</returns>
        /// <exception cref="FaultException{RegistrationFault}">A value is invalid, the username or email
        /// is already used, or the email belongs to an account pending verification.</exception>
        /// <exception cref="FaultException{ServiceFault}">The server could not create the
        /// account.</exception>
        [OperationContract]
        [FaultContract(typeof(RegistrationFault))]
        [FaultContract(typeof(ServiceFault))]
        bool RegisterAccount(string userName, string email, string password, string languageCode);

        /// <summary>
        /// Verifies the account that uses the email with the code sent to it. After five wrong codes,
        /// the unused verification codes of the account are discarded and a new one must be requested;
        /// from then on every code is reported as invalid.
        /// </summary>
        /// <param name="email">Email of the account.</param>
        /// <param name="code">Six digit verification code.</param>
        /// <exception cref="FaultException{RegistrationFault}">The email is invalid, the code is wrong or
        /// expired, or the account is already verified.</exception>
        /// <exception cref="FaultException{ServiceFault}">The server could not verify the
        /// account.</exception>
        [OperationContract]
        [FaultContract(typeof(RegistrationFault))]
        [FaultContract(typeof(ServiceFault))]
        void VerifyAccount(string email, string code);

        /// <summary>
        /// Sends a new verification code to the email of an account pending verification. If no
        /// account uses the email, nothing is sent and the operation still returns true, so the caller
        /// cannot learn which emails are registered. If the previous code of the account was requested
        /// less than 60 seconds before, nothing is sent and the operation also returns true.
        /// </summary>
        /// <param name="email">Email of the account.</param>
        /// <param name="languageCode">Culture code of the email language, such as es-MX or en-US. Any
        /// other value uses English.</param>
        /// <returns>True if the email was sent or no account uses the email; false if the email could
        /// not be sent.</returns>
        /// <exception cref="FaultException{RegistrationFault}">The email is invalid or the account is
        /// already verified.</exception>
        /// <exception cref="FaultException{ServiceFault}">The server could not create the
        /// code.</exception>
        [OperationContract]
        [FaultContract(typeof(RegistrationFault))]
        [FaultContract(typeof(ServiceFault))]
        bool ResendVerificationCode(string email, string languageCode);

        /// <summary>
        /// Sends a password reset code to the email if it belongs to a verified account. The operation
        /// ends the same way whether or not a verified account uses the email, and also when the email
        /// could not be sent, so the caller cannot learn which emails are registered. Creating a new code
        /// discards the unused password reset codes of the account. If the previous code of the account
        /// was requested less than 60 seconds before, nothing is sent and the operation ends the same way.
        /// </summary>
        /// <param name="email">Email of the account.</param>
        /// <param name="languageCode">Culture code of the email language, such as es-MX or en-US. Any
        /// other value uses English.</param>
        /// <exception cref="FaultException{RegistrationFault}">The email is invalid.</exception>
        /// <exception cref="FaultException{ServiceFault}">The server could not create the
        /// code.</exception>
        [OperationContract]
        [FaultContract(typeof(RegistrationFault))]
        [FaultContract(typeof(ServiceFault))]
        void RequestPasswordReset(string email, string languageCode);

        /// <summary>
        /// Replaces the password of the verified account that uses the email, using a password reset
        /// code sent to it. The code is marked as used and the failed sign in attempts and the lockout of
        /// the account are cleared. After five wrong codes, the unused password reset codes of the account
        /// are discarded and a new one must be requested; from then on every code is reported as invalid.
        /// </summary>
        /// <param name="email">Email of the account.</param>
        /// <param name="code">Six digit password reset code.</param>
        /// <param name="newPassword">New password of 8 to 64 characters with at least one letter and one
        /// digit.</param>
        /// <exception cref="FaultException{RegistrationFault}">The email, the code or the password is
        /// invalid, or the code expired. An email without a verified account is reported as an invalid
        /// code.</exception>
        /// <exception cref="FaultException{ServiceFault}">The server could not reset the
        /// password.</exception>
        [OperationContract]
        [FaultContract(typeof(RegistrationFault))]
        [FaultContract(typeof(ServiceFault))]
        void ResetPassword(string email, string code, string newPassword);
    }
}
