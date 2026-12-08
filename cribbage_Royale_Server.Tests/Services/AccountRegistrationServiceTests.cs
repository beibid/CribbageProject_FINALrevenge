using System.Globalization;
using System.ServiceModel;
using cribbage_Royale_DataAccess.DataAccess;
using cribbage_Royale_DataAccess.Models;
using CribbageRoyale.Contracts.FaultContracts;
using CribbageRoyale.Exceptions;
using CribbageRoyale.Server.Mail;
using CribbageRoyale.Server.Services;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace CribbageRoyale.Server.Tests.Services
{
    [TestClass]
    public class AccountRegistrationServiceTests
    {
        private const int AccountId = 12;
        private const int UnknownAccountId = 0;
        private const string UserName = "player_one";
        private const string Email = "player@example.com";
        private const string Password = "secret123";
        private const string Code = "123456";
        private const string LanguageCode = "es-MX";
        private const string SpanishCultureName = "es-MX";
        private const string EnglishLanguageCode = "en-US";

        private Mock<IUserRepository> _userRepositoryMock;
        private Mock<IVerificationCodeRepository> _codeRepositoryMock;
        private Mock<IVerificationEmailSender> _emailSenderMock;
        private AccountRegistrationService _service;

        [TestInitialize]
        public void SetUp()
        {
            _userRepositoryMock = new Mock<IUserRepository>();
            _codeRepositoryMock = new Mock<IVerificationCodeRepository>();
            _emailSenderMock = new Mock<IVerificationEmailSender>();
            _userRepositoryMock.Setup(repository => repository.GetUserId(Email)).Returns(AccountId);
            _userRepositoryMock
                .Setup(repository => repository.GetAccountStatus(AccountId))
                .Returns(AccountStatus.PendingVerification);
            _codeRepositoryMock
                .Setup(repository => repository.CreateCode(AccountId, VerificationCodeRepository.AccountVerificationPurpose, Email))
                .Returns(Code);
            _service = new AccountRegistrationService(
                _userRepositoryMock.Object,
                _codeRepositoryMock.Object,
                _emailSenderMock.Object,
                new Mock<ILogger>().Object);
        }

        [TestMethod]
        public void RegisterAccount_InvalidUserName_RejectsWithInvalidUserName()
        {
            FaultException<RegistrationFault> fault = Assert.ThrowsException<FaultException<RegistrationFault>>(
                () => _service.RegisterAccount("a", Email, Password, LanguageCode));

            Assert.AreEqual(RegistrationFailure.InvalidUserName, fault.Detail.Reason);
        }

        [TestMethod]
        public void RegisterAccount_PasswordWithoutDigits_RejectsWithInvalidPassword()
        {
            FaultException<RegistrationFault> fault = Assert.ThrowsException<FaultException<RegistrationFault>>(
                () => _service.RegisterAccount(UserName, Email, "onlyletters", LanguageCode));

            Assert.AreEqual(RegistrationFailure.InvalidPassword, fault.Detail.Reason);
            _userRepositoryMock.Verify(
                repository => repository.RegisterAccount(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
                Times.Never);
        }

        [TestMethod]
        public void RegisterAccount_UserNameAlreadyTaken_RejectsWithUserNameTaken()
        {
            _userRepositoryMock
                .Setup(repository => repository.RegisterAccount(UserName, Email, Password))
                .Returns(RegistrationOutcome.UsernameAlreadyTaken);

            FaultException<RegistrationFault> fault = Assert.ThrowsException<FaultException<RegistrationFault>>(
                () => _service.RegisterAccount(UserName, Email, Password, LanguageCode));

            Assert.AreEqual(RegistrationFailure.UserNameTaken, fault.Detail.Reason);
        }

        [TestMethod]
        public void RegisterAccount_NewAccount_SendsCodeAndReturnsTrue()
        {
            _userRepositoryMock
                .Setup(repository => repository.RegisterAccount(UserName, Email, Password))
                .Returns(RegistrationOutcome.Success);
            _emailSenderMock.Setup(sender => sender.SendVerificationCode(Email, Code, LanguageCode)).Returns(true);

            bool wasSent = _service.RegisterAccount(UserName, Email, Password, LanguageCode);

            Assert.IsTrue(wasSent);
            _emailSenderMock.Verify(sender => sender.SendVerificationCode(Email, Code, LanguageCode), Times.Once);
        }

        [TestMethod]
        public void RegisterAccount_EmailNotDelivered_ReturnsFalse()
        {
            _userRepositoryMock
                .Setup(repository => repository.RegisterAccount(UserName, Email, Password))
                .Returns(RegistrationOutcome.Success);
            _emailSenderMock.Setup(sender => sender.SendVerificationCode(Email, Code, LanguageCode)).Returns(false);

            bool wasSent = _service.RegisterAccount(UserName, Email, Password, LanguageCode);

            Assert.IsFalse(wasSent);
        }

        [TestMethod]
        public void RegisterAccount_DatabaseFailure_ThrowsServiceFault()
        {
            _userRepositoryMock
                .Setup(repository => repository.RegisterAccount(UserName, Email, Password))
                .Throws(new DataAccessException());

            FaultException<ServiceFault> fault = Assert.ThrowsException<FaultException<ServiceFault>>(
                () => _service.RegisterAccount(UserName, Email, Password, LanguageCode));

            Assert.AreEqual(ServiceFaultCode.DataAccessFailure, fault.Detail.Code);
        }

        [TestMethod]
        public void VerifyAccount_ExpiredCode_RejectsWithExpiredCode()
        {
            _codeRepositoryMock
                .Setup(repository => repository.ValidateAccountCode(Email, Code))
                .Returns(CodeValidationOutcome.ExpiredCode);

            FaultException<RegistrationFault> fault = Assert.ThrowsException<FaultException<RegistrationFault>>(
                () => _service.VerifyAccount(Email, Code));

            Assert.AreEqual(RegistrationFailure.ExpiredCode, fault.Detail.Reason);
        }

        [TestMethod]
        public void VerifyAccount_MalformedCode_RejectsWithoutQueryingRepository()
        {
            FaultException<RegistrationFault> fault = Assert.ThrowsException<FaultException<RegistrationFault>>(
                () => _service.VerifyAccount(Email, "12ab"));

            Assert.AreEqual(RegistrationFailure.InvalidCode, fault.Detail.Reason);
            _codeRepositoryMock.Verify(
                repository => repository.ValidateAccountCode(It.IsAny<string>(), It.IsAny<string>()),
                Times.Never);
        }

        [TestMethod]
        public void VerifyAccount_SuspendedAccount_RejectsWithInvalidCodeWithoutValidating()
        {
            _userRepositoryMock.Setup(repository => repository.GetAccountStatus(AccountId)).Returns(AccountStatus.Suspended);

            FaultException<RegistrationFault> fault = Assert.ThrowsException<FaultException<RegistrationFault>>(
                () => _service.VerifyAccount(Email, Code));

            Assert.AreEqual(RegistrationFailure.InvalidCode, fault.Detail.Reason);
            _codeRepositoryMock.Verify(
                repository => repository.ValidateAccountCode(It.IsAny<string>(), It.IsAny<string>()),
                Times.Never);
        }

        [TestMethod]
        public void VerifyAccount_DeletedAccount_RejectsWithInvalidCode()
        {
            _userRepositoryMock.Setup(repository => repository.GetAccountStatus(AccountId)).Returns(AccountStatus.Deleted);

            FaultException<RegistrationFault> fault = Assert.ThrowsException<FaultException<RegistrationFault>>(
                () => _service.VerifyAccount(Email, Code));

            Assert.AreEqual(RegistrationFailure.InvalidCode, fault.Detail.Reason);
        }

        [TestMethod]
        public void ResendVerificationCode_UnknownEmail_ReturnsTrueWithoutSending()
        {
            _userRepositoryMock.Setup(repository => repository.GetUserId(Email)).Returns(UnknownAccountId);
            _userRepositoryMock.Setup(repository => repository.GetAccountStatus(UnknownAccountId)).Returns(string.Empty);

            bool wasSent = _service.ResendVerificationCode(Email, LanguageCode);

            Assert.IsTrue(wasSent);
            _emailSenderMock.Verify(
                sender => sender.SendVerificationCode(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
                Times.Never);
        }

        [TestMethod]
        public void ResendVerificationCode_VerifiedAccount_RejectsWithAlreadyVerified()
        {
            _userRepositoryMock.Setup(repository => repository.GetAccountStatus(AccountId)).Returns(AccountStatus.Verified);

            FaultException<RegistrationFault> fault = Assert.ThrowsException<FaultException<RegistrationFault>>(
                () => _service.ResendVerificationCode(Email, LanguageCode));

            Assert.AreEqual(RegistrationFailure.AlreadyVerified, fault.Detail.Reason);
        }

        [TestMethod]
        public void ResendVerificationCode_PendingAccount_SendsNewCode()
        {
            _userRepositoryMock
                .Setup(repository => repository.GetAccountStatus(AccountId))
                .Returns(AccountStatus.PendingVerification);
            _emailSenderMock.Setup(sender => sender.SendVerificationCode(Email, Code, LanguageCode)).Returns(true);

            bool wasSent = _service.ResendVerificationCode(Email, LanguageCode);

            Assert.IsTrue(wasSent);
            _emailSenderMock.Verify(sender => sender.SendVerificationCode(Email, Code, LanguageCode), Times.Once);
        }

        [TestMethod]
        public void ResolveCulture_SpanishCode_ReturnsSpanishCulture()
        {
            CultureInfo culture = VerificationEmailSender.ResolveCulture(LanguageCode);

            Assert.AreEqual(SpanishCultureName, culture.Name);
        }

        [TestMethod]
        public void ResolveCulture_EnglishCode_ReturnsInvariantCulture()
        {
            CultureInfo culture = VerificationEmailSender.ResolveCulture(EnglishLanguageCode);

            Assert.AreEqual(CultureInfo.InvariantCulture, culture);
        }
    }
}
