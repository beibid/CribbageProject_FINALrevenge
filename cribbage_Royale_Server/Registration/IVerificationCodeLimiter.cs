namespace CribbageRoyale.Server.Registration
{
    public interface IVerificationCodeLimiter
    {
        bool RegisterCodeRequest(int accountId, string purpose);

        bool RegisterFailedAttempt(int accountId, string purpose);

        void ClearFailedAttempts(int accountId, string purpose);
    }
}
