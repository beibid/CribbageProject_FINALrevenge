using System.Runtime.Serialization;

namespace CribbageRoyale.Contracts.FaultContracts
{
    /// <summary>
    /// Reason why a registration or verification operation was rejected.
    /// </summary>
    [DataContract]
    public enum RegistrationFailure
    {
        /// <summary>
        /// The username is empty or does not meet the username rules.
        /// </summary>
        [EnumMember]
        InvalidUserName = 0,

        /// <summary>
        /// The email is empty, too long, or does not have a valid format.
        /// </summary>
        [EnumMember]
        InvalidEmail = 1,

        /// <summary>
        /// The password does not meet the password rules.
        /// </summary>
        [EnumMember]
        InvalidPassword = 2,

        /// <summary>
        /// Another account already uses the username.
        /// </summary>
        [EnumMember]
        UserNameTaken = 3,

        /// <summary>
        /// A verified account already uses the email.
        /// </summary>
        [EnumMember]
        EmailTaken = 4,

        /// <summary>
        /// An account that uses the email is still waiting for verification.
        /// </summary>
        [EnumMember]
        PendingVerification = 5,

        /// <summary>
        /// The verification code is wrong or does not belong to the email.
        /// </summary>
        [EnumMember]
        InvalidCode = 6,

        /// <summary>
        /// The verification code expired.
        /// </summary>
        [EnumMember]
        ExpiredCode = 7,

        /// <summary>
        /// The account is already verified.
        /// </summary>
        [EnumMember]
        AlreadyVerified = 8
    }
}
