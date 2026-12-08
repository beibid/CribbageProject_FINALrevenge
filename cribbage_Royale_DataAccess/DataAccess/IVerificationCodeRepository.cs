using cribbage_Royale_DataAccess.Models;

namespace cribbage_Royale_DataAccess.DataAccess
{
    public interface IVerificationCodeRepository
    {
        string CreateCode(int userId, string purpose, string email);

        CodeValidationOutcome ValidateAccountCode(string email, string code);

        CodeValidationOutcome ResetPassword(string email, string code, string newPassword);

        void DiscardUnusedCodes(int userId, string purpose);
    }
}
