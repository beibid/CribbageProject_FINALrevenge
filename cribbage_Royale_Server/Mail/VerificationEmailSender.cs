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
            CultureInfo culture = ResolveCulture(languageCode);
            string subject = MailLang.ResourceManager.GetString(nameof(MailLang.VerificationSubject), culture);
            string body = string.Format(
                culture,
                MailLang.ResourceManager.GetString(nameof(MailLang.VerificationBodyFormat), culture),
                code);

            return SendMessage(recipient, subject, body);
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
    }
}
