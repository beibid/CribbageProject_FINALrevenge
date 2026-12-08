using cribbage_Royale_DataAccess.Models;

namespace cribbage_Royale_DataAccess.DataAccess
{
    public interface IPlayerProfileRepository
    {
        bool IsAccountAvailable(int accountId);

        PublicProfileSummary GetPublicProfile(int viewerAccountId, int targetAccountId);
    }
}
