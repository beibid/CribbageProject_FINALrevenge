using System;
using System.Globalization;
using System.ServiceModel;
using cribbage_Royale_DataAccess.DataAccess;
using cribbage_Royale_DataAccess.Models;
using CribbageRoyale.Contracts.FaultContracts;
using CribbageRoyale.Exceptions;
using CribbageRoyale.Server.Mail;
using CribbageRoyale.Server.Registration;
using CribbageRoyale.Server.Services;
using CribbageRoyale.Server.Timing;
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
        private const string NewPassword = "newSecret456";
        private const string LanguageCode = "es-MX";
        private const string SpanishCultureName = "es-MX";
        private const string EnglishLanguageCode = "en-US";
        private const string WrongCode = "654321";
        private const int AttemptsBeforeLimit = 4;
        private const int AttemptsToReachLimit = 5;
        private const int SecondsBeforeWaitEnds = 59;
        private const int SecondsWhenWaitEnds = 60;

        private static readonly DateTime FixedTime = new DateTime(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);

        private Mock<IUserRepository> _userRepositoryMock;
        private Mock<IVerificationCodeRepository> _codeRepositoryMock;
        private Mock<IVerificationEmailSender> _emailSenderMock;
        private Mock<IClock> _clockMock;
        private DateTime _currentTime;
        private AccountRegistrationService _service;

        [TestInitialize]
        public void SetUp()
        {
            _userRepositoryMock = new Mock<IUserRepository>();
            _codeRepositoryMock = new Mock<IVerificationCodeRepository>();
            _emailSenderMock = new Mock<IVerificationEmailSender>();
            _clockMock = new Mock<IClock>();
            _currentTime = FixedTime;
            _clockMock.Setup(clock => clock.UtcNow).Returns(() => _currentTime);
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
                new VerificationCodeLimiter(_clockMock.Object),
                new Mock<ILogger>().Object);
        }

        private void SubmitWrongVerificationCodes(int attempts)
        {
            _codeRepositoryMock
                .Setup(repository => repository.ValidateAccountCode(Email, WrongCode))
                .Returns(CodeValidationOutcome.InvalidCode);

            for (int attempt = 0; attempt < attempts; attempt++)
            {
                Assert.ThrowsException<FaultException<RegistrationFault>>(() => _service.VerifyAccount(Email, WrongCode));
            }
        }

        private void SubmitWrongResetCodes(int attempts)
        {
            _codeRepositoryMock
                .Setup(repository => repository.ResetPassword(Email, WrongCode, NewPassword))
                .Returns(CodeValidationOutcome.InvalidCode);

            for (int attempt = 0; attempt < attempts; attempt++)
            {
                Assert.ThrowsException<FaultException<RegistrationFault>>(
                    () => _service.ResetPassword(Email, WrongCode, NewPassword));
            }
        }

        private void SetUpVerifiedAccountWithResetCode()
        {
            _userRepositoryMock.Setup(repository => repository.GetAccountStatus(AccountId)).Returns(AccountStatus.Verified);
            _codeRepositoryMock
                .Setup(repository => repository.CreateCode(AccountId, VerificationCodeRepository.PasswordResetPurpose, Email))
                .Returns(Code);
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
        public void RequestPasswordReset_InvalidEmail_RejectsWithoutQueryingRepository()
        {
            FaultException<RegistrationFault> fault = Assert.ThrowsException<FaultException<RegistrationFault>>(
                () => _service.RequestPasswordReset("not-an-email", LanguageCode));

            Assert.AreEqual(RegistrationFailure.InvalidEmail, fault.Detail.Reason);
            _userRepositoryMock.Verify(repository => repository.GetUserId(It.IsAny<string>()), Times.Never);
        }

        [TestMethod]
        public void RequestPasswordReset_VerifiedAccount_SendsPasswordResetCode()
        {
            _userRepositoryMock.Setup(repository => repository.GetAccountStatus(AccountId)).Returns(AccountStatus.Verified);
            _codeRepositoryMock
                .Setup(repository => repository.CreateCode(AccountId, VerificationCodeRepository.PasswordResetPurpose, Email))
                .Returns(Code);
            _emailSenderMock.Setup(sender => sender.SendPasswordResetCode(Email, Code, LanguageCode)).Returns(true);

            _service.RequestPasswordReset(Email, LanguageCode);

            _emailSenderMock.Verify(sender => sender.SendPasswordResetCode(Email, Code, LanguageCode), Times.Once);
        }

        [TestMethod]
        public void RequestPasswordReset_UnknownEmail_EndsWithoutCreatingCode()
        {
            _userRepositoryMock.Setup(repository => repository.GetUserId(Email)).Returns(UnknownAccountId);
            _userRepositoryMock.Setup(repository => repository.GetAccountStatus(UnknownAccountId)).Returns(string.Empty);

            _service.RequestPasswordReset(Email, LanguageCode);

            _codeRepositoryMock.Verify(
                repository => repository.CreateCode(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>()),
                Times.Never);
            _emailSenderMock.Verify(
                sender => sender.SendPasswordResetCode(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
                Times.Never);
        }

        [DataTestMethod]
        [DataRow(AccountStatus.PendingVerification)]
        [DataRow(AccountStatus.Suspended)]
        [DataRow(AccountStatus.Deleted)]
        public void RequestPasswordReset_AccountNotVerified_EndsWithoutCreatingCode(string status)
        {
            _userRepositoryMock.Setup(repository => repository.GetAccountStatus(AccountId)).Returns(status);

            _service.RequestPasswordReset(Email, LanguageCode);

            _codeRepositoryMock.Verify(
                repository => repository.CreateCode(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>()),
                Times.Never);
            _emailSenderMock.Verify(
                sender => sender.SendPasswordResetCode(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
                Times.Never);
        }

        [TestMethod]
        public void RequestPasswordReset_EmailNotDelivered_EndsWithoutFault()
        {
            _userRepositoryMock.Setup(repository => repository.GetAccountStatus(AccountId)).Returns(AccountStatus.Verified);
            _codeRepositoryMock
                .Setup(repository => repository.CreateCode(AccountId, VerificationCodeRepository.PasswordResetPurpose, Email))
                .Returns(Code);
            _emailSenderMock.Setup(sender => sender.SendPasswordResetCode(Email, Code, LanguageCode)).Returns(false);

            _service.RequestPasswordReset(Email, LanguageCode);

            _emailSenderMock.Verify(sender => sender.SendPasswordResetCode(Email, Code, LanguageCode), Times.Once);
        }

        [TestMethod]
        public void RequestPasswordReset_DatabaseFailure_ThrowsServiceFault()
        {
            _userRepositoryMock.Setup(repository => repository.GetUserId(Email)).Throws(new DataAccessException());

            FaultException<ServiceFault> fault = Assert.ThrowsException<FaultException<ServiceFault>>(
                () => _service.RequestPasswordReset(Email, LanguageCode));

            Assert.AreEqual(ServiceFaultCode.DataAccessFailure, fault.Detail.Code);
        }

        [TestMethod]
        public void ResetPassword_PasswordWithoutDigits_RejectsWithoutResetting()
        {
            FaultException<RegistrationFault> fault = Assert.ThrowsException<FaultException<RegistrationFault>>(
                () => _service.ResetPassword(Email, Code, "onlyletters"));

            Assert.AreEqual(RegistrationFailure.InvalidPassword, fault.Detail.Reason);
            _codeRepositoryMock.Verify(
                repository => repository.ResetPassword(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
                Times.Never);
        }

        [TestMethod]
        public void ResetPassword_MalformedCode_RejectsWithoutResetting()
        {
            FaultException<RegistrationFault> fault = Assert.ThrowsException<FaultException<RegistrationFault>>(
                () => _service.ResetPassword(Email, "12ab", NewPassword));

            Assert.AreEqual(RegistrationFailure.InvalidCode, fault.Detail.Reason);
            _codeRepositoryMock.Verify(
                repository => repository.ResetPassword(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
                Times.Never);
        }

        [TestMethod]
        public void ResetPassword_InvalidCode_RejectsWithInvalidCode()
        {
            _codeRepositoryMock
                .Setup(repository => repository.ResetPassword(Email, Code, NewPassword))
                .Returns(CodeValidationOutcome.InvalidCode);

            FaultException<RegistrationFault> fault = Assert.ThrowsException<FaultException<RegistrationFault>>(
                () => _service.ResetPassword(Email, Code, NewPassword));

            Assert.AreEqual(RegistrationFailure.InvalidCode, fault.Detail.Reason);
        }

        [TestMethod]
        public void ResetPassword_ExpiredCode_RejectsWithExpiredCode()
        {
            _codeRepositoryMock
                .Setup(repository => repository.ResetPassword(Email, Code, NewPassword))
                .Returns(CodeValidationOutcome.ExpiredCode);

            FaultException<RegistrationFault> fault = Assert.ThrowsException<FaultException<RegistrationFault>>(
                () => _service.ResetPassword(Email, Code, NewPassword));

            Assert.AreEqual(RegistrationFailure.ExpiredCode, fault.Detail.Reason);
        }

        [TestMethod]
        public void ResetPassword_ValidCode_ResetsPassword()
        {
            _codeRepositoryMock
                .Setup(repository => repository.ResetPassword(Email, Code, NewPassword))
                .Returns(CodeValidationOutcome.Valid);

            _service.ResetPassword(Email, Code, NewPassword);

            _codeRepositoryMock.Verify(repository => repository.ResetPassword(Email, Code, NewPassword), Times.Once);
        }

        [TestMethod]
        public void ResetPassword_DatabaseFailure_ThrowsServiceFault()
        {
            _codeRepositoryMock
                .Setup(repository => repository.ResetPassword(Email, Code, NewPassword))
                .Throws(new DataAccessException());

            FaultException<ServiceFault> fault = Assert.ThrowsException<FaultException<ServiceFault>>(
                () => _service.ResetPassword(Email, Code, NewPassword));

            Assert.AreEqual(ServiceFaultCode.DataAccessFailure, fault.Detail.Code);
        }

        [TestMethod]
        public void VerifyAccount_FourWrongCodes_KeepsUnusedCodes()
        {
            SubmitWrongVerificationCodes(AttemptsBeforeLimit);

            _codeRepositoryMock.Verify(
                repository => repository.DiscardUnusedCodes(It.IsAny<int>(), It.IsAny<string>()),
                Times.Never);
        }

        [TestMethod]
        public void VerifyAccount_FifthWrongCode_DiscardsUnusedVerificationCodes()
        {
            SubmitWrongVerificationCodes(AttemptsToReachLimit);

            _codeRepositoryMock.Verify(
                repository => repository.DiscardUnusedCodes(AccountId, VerificationCodeRepository.AccountVerificationPurpose),
                Times.Once);
        }

        [TestMethod]
        public void VerifyAccount_FifthWrongCode_RejectsWithInvalidCode()
        {
            SubmitWrongVerificationCodes(AttemptsBeforeLimit);

            FaultException<RegistrationFault> fault = Assert.ThrowsException<FaultException<RegistrationFault>>(
                () => _service.VerifyAccount(Email, WrongCode));

            Assert.AreEqual(RegistrationFailure.InvalidCode, fault.Detail.Reason);
        }

        [TestMethod]
        public void VerifyAccount_ValidCodeAfterWrongCodes_RestartsAttemptCount()
        {
            SubmitWrongVerificationCodes(AttemptsBeforeLimit);
            _codeRepositoryMock
                .Setup(repository => repository.ValidateAccountCode(Email, Code))
                .Returns(CodeValidationOutcome.Valid);
            _service.VerifyAccount(Email, Code);

            SubmitWrongVerificationCodes(AttemptsBeforeLimit);

            _codeRepositoryMock.Verify(
                repository => repository.DiscardUnusedCodes(It.IsAny<int>(), It.IsAny<string>()),
                Times.Never);
        }

        [TestMethod]
        public void ResetPassword_FifthWrongCode_DiscardsUnusedResetCodes()
        {
            SubmitWrongResetCodes(AttemptsToReachLimit);

            _codeRepositoryMock.Verify(
                repository => repository.DiscardUnusedCodes(AccountId, VerificationCodeRepository.PasswordResetPurpose),
                Times.Once);
        }

        [TestMethod]
        public void ResetPassword_UnknownEmail_DoesNotCountAttempts()
        {
            _userRepositoryMock.Setup(repository => repository.GetUserId(Email)).Returns(UnknownAccountId);

            SubmitWrongResetCodes(AttemptsToReachLimit);

            _codeRepositoryMock.Verify(
                repository => repository.DiscardUnusedCodes(It.IsAny<int>(), It.IsAny<string>()),
                Times.Never);
        }

        [TestMethod]
        public void ResetPassword_NewCodeRequested_RestartsAttemptCount()
        {
            SetUpVerifiedAccountWithResetCode();
            _service.RequestPasswordReset(Email, LanguageCode);
            SubmitWrongResetCodes(AttemptsBeforeLimit);
            _currentTime = FixedTime.AddSeconds(SecondsWhenWaitEnds);
            _service.RequestPasswordReset(Email, LanguageCode);

            SubmitWrongResetCodes(AttemptsBeforeLimit);

            _codeRepositoryMock.Verify(
                repository => repository.DiscardUnusedCodes(It.IsAny<int>(), It.IsAny<string>()),
                Times.Never);
        }

        [TestMethod]
        public void RequestPasswordReset_SecondRequestBeforeWaitEnds_SendsNothing()
        {
            SetUpVerifiedAccountWithResetCode();
            _service.RequestPasswordReset(Email, LanguageCode);
            _currentTime = FixedTime.AddSeconds(SecondsBeforeWaitEnds);

            _service.RequestPasswordReset(Email, LanguageCode);

            _codeRepositoryMock.Verify(
                repository => repository.CreateCode(AccountId, VerificationCodeRepository.PasswordResetPurpose, Email),
                Times.Once);
            _emailSenderMock.Verify(sender => sender.SendPasswordResetCode(Email, Code, LanguageCode), Times.Once);
        }

        [TestMethod]
        public void RequestPasswordReset_SecondRequestWhenWaitEnds_SendsNewCode()
        {
            SetUpVerifiedAccountWithResetCode();
            _service.RequestPasswordReset(Email, LanguageCode);
            _currentTime = FixedTime.AddSeconds(SecondsWhenWaitEnds);

            _service.RequestPasswordReset(Email, LanguageCode);

            _emailSenderMock.Verify(sender => sender.SendPasswordResetCode(Email, Code, LanguageCode), Times.Exactly(2));
        }

        [TestMethod]
        public void ResendVerificationCode_RequestBeforeWaitEnds_ReturnsTrueWithoutSending()
        {
            _emailSenderMock.Setup(sender => sender.SendVerificationCode(Email, Code, LanguageCode)).Returns(true);
            _service.ResendVerificationCode(Email, LanguageCode);
            _currentTime = FixedTime.AddSeconds(SecondsBeforeWaitEnds);

            bool wasSent = _service.ResendVerificationCode(Email, LanguageCode);

            Assert.IsTrue(wasSent);
            _emailSenderMock.Verify(sender => sender.SendVerificationCode(Email, Code, LanguageCode), Times.Once);
        }

        [TestMethod]
        public void ResendVerificationCode_RightAfterRegistration_SendsNothing()
        {
            _userRepositoryMock
                .Setup(repository => repository.RegisterAccount(UserName, Email, Password))
                .Returns(RegistrationOutcome.Success);
            _emailSenderMock.Setup(sender => sender.SendVerificationCode(Email, Code, LanguageCode)).Returns(true);
            _service.RegisterAccount(UserName, Email, Password, LanguageCode);

            _service.ResendVerificationCode(Email, LanguageCode);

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
