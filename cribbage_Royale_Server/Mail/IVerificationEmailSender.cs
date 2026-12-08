namespace CribbageRoyale.Server.Mail
{
    public interface IVerificationEmailSender
    {
        bool SendVerificationCode(string recipient, string code, string languageCode);

        bool SendPasswordResetCode(string recipient, string code, string languageCode);
    }
}
