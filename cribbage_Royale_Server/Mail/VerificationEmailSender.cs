using System.Globalization;
using Microsoft.Extensions.Logging;

namespace CribbageRoyale.Server.Mail
{
    public class VerificationEmailSender : EmailSender, IVerificationEmailSender
    {
        private const string SpanishCultureCode = "es-MX";

        public VerificationEmailSender(ILogger logger) : base(logger)
        {
        }

        public bool SendVerificationCode(string recipient, string code, string languageCode)
        {
            return SendCode(
                recipient,
                code,
                languageCode,
                nameof(MailLang.VerificationSubject),
                nameof(MailLang.VerificationBodyFormat));
        }

        public bool SendPasswordResetCode(string recipient, string code, string languageCode)
        {
            return SendCode(
                recipient,
                code,
                languageCode,
                nameof(MailLang.PasswordResetSubject),
                nameof(MailLang.PasswordResetBodyFormat));
        }

        public static CultureInfo ResolveCulture(string languageCode)
        {
            CultureInfo culture = CultureInfo.InvariantCulture;

            if (languageCode == SpanishCultureCode)
            {
                culture = new CultureInfo(SpanishCultureCode);
            }

            return culture;
        }

        private bool SendCode(
            string recipient, string code, string languageCode, string subjectKey, string bodyFormatKey)
        {
            CultureInfo culture = ResolveCulture(languageCode);
            string subject = MailLang.ResourceManager.GetString(subjectKey, culture);
            string body = string.Format(
                culture,
                MailLang.ResourceManager.GetString(bodyFormatKey, culture),
                code);

            return SendMessage(recipient, subject, body);
        }
    }
}
