using System.Collections.Generic;
using cribbage_Royale_DataAccess.Models;

namespace cribbage_Royale_DataAccess.DataAccess
{
    public interface IBlockRepository
    {
        List<BlockedPlayerSummary> GetBlockedPlayers(int accountId);

        bool BlockPlayer(int accountId, int blockedAccountId);

        bool UnblockPlayer(int accountId, int blockedAccountId);
    }
}
