using System;
using System.Collections.Generic;
using System.Data.Entity.Core;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Linq;
using cribbage_Royale_DataAccess.Models;
using CribbageRoyale.Exceptions;

namespace cribbage_Royale_DataAccess.DataAccess
{
    public class BlockRepository : IBlockRepository
    {
        private const int BlockedPlayerListLimit = 500;
        private const string BlockedPlayersQueryFailureMessage = "The blocked players could not be queried.";
        private const string BlockFailureMessage = "The player could not be blocked.";
        private const string UnblockFailureMessage = "The player could not be unblocked.";

        public List<BlockedPlayerSummary> GetBlockedPlayers(int accountId)
        {
            return Execute(context => QueryBlockedPlayers(context, accountId), BlockedPlayersQueryFailureMessage);
        }

        public bool BlockPlayer(int accountId, int blockedAccountId)
        {
            return Execute(context => AddBlock(context, accountId, blockedAccountId), BlockFailureMessage);
        }

        public bool UnblockPlayer(int accountId, int blockedAccountId)
        {
            return Execute(context => RemoveBlock(context, accountId, blockedAccountId), UnblockFailureMessage);
        }

        private TResult Execute<TResult>(Func<CribbageEntities, TResult> operation, string failureMessage)
        {
            TResult result;

            try
            {
                using (CribbageEntities context = new CribbageEntities())
                {
                    result = operation(context);
                }
            }
            catch (DbUpdateException updateException)
            {
                throw new DataAccessException(failureMessage, updateException);
            }
            catch (EntityException entityException)
            {
                throw new DataAccessException(failureMessage, entityException);
            }
            catch (SqlException sqlException)
            {
                throw new DataAccessException(failureMessage, sqlException);
            }

            return result;
        }

        private List<BlockedPlayerSummary> QueryBlockedPlayers(CribbageEntities context, int accountId)
        {
            return (from block in context.user_block
                    join account in context.account on block.blocked_account_id equals account.account_id
                    join profile in context.player_profile on block.blocked_account_id equals profile.account_id
                    where block.blocker_account_id == accountId
                    orderby block.blocked_at descending
                    select new BlockedPlayerSummary
                    {
                        AccountId = account.account_id,
                        DisplayName = profile.display_name,
                        Username = account.username,
                        BlockDate = block.blocked_at
                    })
                    .Take(BlockedPlayerListLimit)
                    .ToList();
        }

        private bool AddBlock(CribbageEntities context, int accountId, int blockedAccountId)
        {
            bool isAlreadyBlocked = context.user_block.Any(block =>
                block.blocker_account_id == accountId && block.blocked_account_id == blockedAccountId);

            if (!isAlreadyBlocked)
            {
                user_block newBlock = new user_block();
                newBlock.blocker_account_id = accountId;
                newBlock.blocked_account_id = blockedAccountId;
                newBlock.blocked_at = DateTime.Now;
                context.user_block.Add(newBlock);
            }

            context.friendship.RemoveRange(QueryActiveFriendships(context, accountId, blockedAccountId));
            context.SaveChanges();

            return !isAlreadyBlocked;
        }

        private List<friendship> QueryActiveFriendships(CribbageEntities context, int firstAccountId, int secondAccountId)
        {
            return context.friendship
                .Where(friendship =>
                    (friendship.requester_account_id == firstAccountId && friendship.addressee_account_id == secondAccountId)
                    || (friendship.requester_account_id == secondAccountId && friendship.addressee_account_id == firstAccountId))
                .Where(friendship =>
                    friendship.status == FriendshipStatus.Accepted || friendship.status == FriendshipStatus.Pending)
                .ToList();
        }

        private bool RemoveBlock(CribbageEntities context, int accountId, int blockedAccountId)
        {
            user_block existingBlock = context.user_block.FirstOrDefault(block =>
                block.blocker_account_id == accountId && block.blocked_account_id == blockedAccountId);

            if (existingBlock != null)
            {
                context.user_block.Remove(existingBlock);
                context.SaveChanges();
            }

            return existingBlock != null;
        }
    }
}
