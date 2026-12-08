using System;
using System.Data.Entity.Core;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using cribbage_Royale_DataAccess.Models;
using CribbageRoyale.Exceptions;

namespace cribbage_Royale_DataAccess.DataAccess
{
    public class VerificationCodeRepository : IVerificationCodeRepository
    {
        public const string AccountVerificationPurpose = "ACCOUNT_VERIFICATION";
        public const string PasswordResetPurpose = "PASSWORD_RESET";
        public const string EmailChangePurpose = "EMAIL_CHANGE";

        private const int CodeValidityHours = 24;
        private const int RandomByteCount = 4;
        private const int CodeUpperBound = 1000000;
        private const int PositiveValueMask = 0x7FFFFFFF;
        private const string CodeFormat = "D6";
        private const string HashByteSeparator = "-";
        private const string CodeCreationFailureMessage = "The verification code could not be saved.";
        private const string CodeValidationFailureMessage = "The verification code could not be validated.";
        private const string PasswordResetFailureMessage = "The password could not be reset.";
        private const string CodeDiscardFailureMessage = "The unused verification codes could not be discarded.";

        public string CreateCode(int userId, string purpose, string email)
        {
            string code;

            try
            {
                code = SaveCode(userId, purpose, email);
            }
            catch (DbUpdateException updateException)
            {
                throw new DataAccessException(CodeCreationFailureMessage, updateException);
            }
            catch (EntityException entityException)
            {
                throw new DataAccessException(CodeCreationFailureMessage, entityException);
            }
            catch (SqlException sqlException)
            {
                throw new DataAccessException(CodeCreationFailureMessage, sqlException);
            }

            return code;
        }

        public CodeValidationOutcome ValidateAccountCode(string email, string code)
        {
            CodeValidationOutcome outcome;

            try
            {
                outcome = EvaluateAccount(email, code);
            }
            catch (DbUpdateException updateException)
            {
                throw new DataAccessException(CodeValidationFailureMessage, updateException);
            }
            catch (EntityException entityException)
            {
                throw new DataAccessException(CodeValidationFailureMessage, entityException);
            }
            catch (SqlException sqlException)
            {
                throw new DataAccessException(CodeValidationFailureMessage, sqlException);
            }

            return outcome;
        }

        public CodeValidationOutcome ResetPassword(string email, string code, string newPassword)
        {
            CodeValidationOutcome outcome;

            try
            {
                outcome = EvaluatePasswordReset(email, code, newPassword);
            }
            catch (DbUpdateException updateException)
            {
                throw new DataAccessException(PasswordResetFailureMessage, updateException);
            }
            catch (EntityException entityException)
            {
                throw new DataAccessException(PasswordResetFailureMessage, entityException);
            }
            catch (SqlException sqlException)
            {
                throw new DataAccessException(PasswordResetFailureMessage, sqlException);
            }

            return outcome;
        }

        public void DiscardUnusedCodes(int userId, string purpose)
        {
            try
            {
                using (CribbageEntities context = new CribbageEntities())
                {
                    DiscardUnusedCodes(context, userId, purpose);
                    context.SaveChanges();
                }
            }
            catch (DbUpdateException updateException)
            {
                throw new DataAccessException(CodeDiscardFailureMessage, updateException);
            }
            catch (EntityException entityException)
            {
                throw new DataAccessException(CodeDiscardFailureMessage, entityException);
            }
            catch (SqlException sqlException)
            {
                throw new DataAccessException(CodeDiscardFailureMessage, sqlException);
            }
        }

        private string SaveCode(int userId, string purpose, string email)
        {
            string code = GenerateCode();

            using (CribbageEntities context = new CribbageEntities())
            {
                if (purpose == PasswordResetPurpose)
                {
                    DiscardUnusedCodes(context, userId, purpose);
                }

                verification_code verificationCode = new verification_code
                {
                    account_id = userId,
                    code_type = purpose,
                    code_value = ComputeHash(code),
                    target_email = email,
                    created_at = DateTime.Now,
                    expires_at = DateTime.Now.AddHours(CodeValidityHours)
                };

                context.verification_code.Add(verificationCode);
                context.SaveChanges();
            }

            return code;
        }

        private void DiscardUnusedCodes(CribbageEntities context, int userId, string purpose)
        {
            DateTime discardedAt = DateTime.Now;
            IQueryable<verification_code> unusedCodes = context.verification_code
                .Where(item => item.account_id == userId
                    && item.code_type == purpose
                    && item.used_at == null);

            foreach (verification_code unusedCode in unusedCodes)
            {
                unusedCode.used_at = discardedAt;
            }
        }

        private CodeValidationOutcome EvaluateAccount(string email, string code)
        {
            CodeValidationOutcome outcome;

            using (CribbageEntities context = new CribbageEntities())
            {
                account account = context.account.FirstOrDefault(user => user.email == email);

                if (account == null)
                {
                    outcome = CodeValidationOutcome.InvalidCode;
                }
                else if (account.account_status == AccountStatus.Verified)
                {
                    outcome = CodeValidationOutcome.AccountAlreadyVerified;
                }
                else if (account.account_status != AccountStatus.PendingVerification)
                {
                    outcome = CodeValidationOutcome.InvalidCode;
                }
                else
                {
                    outcome = EvaluateStoredCode(context, account, code);
                }
            }

            return outcome;
        }

        private CodeValidationOutcome EvaluateStoredCode(
            CribbageEntities context, account account, string code)
        {
            CodeValidationOutcome outcome;
            verification_code storedCode = FindUnusedCode(
                context, account.account_id, AccountVerificationPurpose, code);

            if (storedCode == null)
            {
                outcome = CodeValidationOutcome.InvalidCode;
            }
            else if (storedCode.expires_at < DateTime.Now)
            {
                outcome = CodeValidationOutcome.ExpiredCode;
            }
            else
            {
                ActivateAccount(context, account, storedCode);
                outcome = CodeValidationOutcome.Valid;
            }

            return outcome;
        }

        private void ActivateAccount(
            CribbageEntities context, account account, verification_code storedCode)
        {
            storedCode.used_at = DateTime.Now;
            account.account_status = AccountStatus.Verified;
            context.SaveChanges();
        }

        private CodeValidationOutcome EvaluatePasswordReset(string email, string code, string newPassword)
        {
            CodeValidationOutcome outcome = CodeValidationOutcome.InvalidCode;

            using (CribbageEntities context = new CribbageEntities())
            {
                account account = context.account.FirstOrDefault(user => user.email == email);

                if (account != null && account.account_status == AccountStatus.Verified)
                {
                    outcome = EvaluateResetCode(context, account, code, newPassword);
                }
            }

            return outcome;
        }

        private CodeValidationOutcome EvaluateResetCode(
            CribbageEntities context, account account, string code, string newPassword)
        {
            CodeValidationOutcome outcome;
            verification_code storedCode = FindUnusedCode(
                context, account.account_id, PasswordResetPurpose, code);

            if (storedCode == null)
            {
                outcome = CodeValidationOutcome.InvalidCode;
            }
            else if (storedCode.expires_at < DateTime.Now)
            {
                outcome = CodeValidationOutcome.ExpiredCode;
            }
            else
            {
                ApplyPasswordReset(context, account, storedCode, newPassword);
                outcome = CodeValidationOutcome.Valid;
            }

            return outcome;
        }

        private void ApplyPasswordReset(
            CribbageEntities context, account account, verification_code storedCode, string newPassword)
        {
            storedCode.used_at = DateTime.Now;
            account.password_hash = BCrypt.Net.BCrypt.HashPassword(newPassword);
            account.failed_attempts = 0;
            account.lockout_ends_at = null;
            context.SaveChanges();
        }

        private verification_code FindUnusedCode(
            CribbageEntities context, int accountId, string purpose, string code)
        {
            string hashedCode = ComputeHash(code);

            return context.verification_code
                .Where(item => item.account_id == accountId
                    && item.code_type == purpose
                    && item.code_value == hashedCode
                    && item.used_at == null)
                .OrderByDescending(item => item.created_at)
                .FirstOrDefault();
        }

        private string GenerateCode()
        {
            byte[] randomBytes = new byte[RandomByteCount];

            using (RNGCryptoServiceProvider generator = new RNGCryptoServiceProvider())
            {
                generator.GetBytes(randomBytes);
            }

            int randomValue = BitConverter.ToInt32(randomBytes, 0) & PositiveValueMask;

            return (randomValue % CodeUpperBound).ToString(CodeFormat, CultureInfo.InvariantCulture);
        }

        private string ComputeHash(string code)
        {
            string hashedCode;

            using (SHA256 algorithm = SHA256.Create())
            {
                byte[] hashBytes = algorithm.ComputeHash(Encoding.UTF8.GetBytes(code));
                hashedCode = BitConverter.ToString(hashBytes)
                    .Replace(HashByteSeparator, string.Empty)
                    .ToLowerInvariant();
            }

            return hashedCode;
        }
    }
}