using System;
using System.Data.Entity.Core;
using System.Data.SqlClient;
using System.Linq;
using cribbage_Royale_DataAccess.Models;
using CribbageRoyale.Exceptions;

namespace cribbage_Royale_DataAccess.DataAccess
{
    public class PlayerProfileRepository : IPlayerProfileRepository
    {
        private const string VerifiedAccountStatus = "VERIFIED";
        private const long NoPendingRequestId = 0;
        private const string AvailabilityQueryFailureMessage = "The account availability could not be queried.";
        private const string PublicProfileQueryFailureMessage = "The public profile could not be queried.";

        public bool IsAccountAvailable(int accountId)
        {
            return Execute(context => IsVerifiedAccount(context, accountId), AvailabilityQueryFailureMessage);
        }

        public PublicProfileSummary GetPublicProfile(int viewerAccountId, int targetAccountId)
        {
            return Execute(
                context => BuildPublicProfile(context, viewerAccountId, targetAccountId),
                PublicProfileQueryFailureMessage);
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

        private bool IsVerifiedAccount(CribbageEntities context, int accountId)
        {
            return context.account
                .Where(account => account.account_id == accountId)
                .Any(account => account.account_status == VerifiedAccountStatus);
        }

        private PublicProfileSummary BuildPublicProfile(CribbageEntities context, int viewerAccountId, int targetAccountId)
        {
            account targetUserEntity = context.account.First(userRow => userRow.account_id == targetAccountId);
            player_profile targetProfileEntity = context.player_profile.First(profileRow => profileRow.account_id == targetAccountId);

            PublicProfileSummary summary = new PublicProfileSummary();
            summary.AccountId = targetAccountId;
            summary.DisplayName = targetProfileEntity.display_name;
            summary.Username = targetUserEntity.username;
            summary.RegistrationDate = targetUserEntity.registered_at;
            summary.MatchesPlayed = targetProfileEntity.matches_played;
            summary.Wins = targetProfileEntity.wins;
            summary.WinPercentage = CalculateWinPercentage(targetProfileEntity.matches_played, targetProfileEntity.wins);
            summary.SkillLevel = targetProfileEntity.skill_level;
            FillRelationship(summary, context, viewerAccountId, targetAccountId);

            return summary;
        }

        private decimal CalculateWinPercentage(int matchesPlayed, int wins)
        {
            decimal winPercentage;
            if (matchesPlayed == 0)
            {
                winPercentage = 0m;
            }
            else
            {
                winPercentage = Math.Round(wins * 100m / matchesPlayed, 2);
            }
            return winPercentage;
        }

        private void FillRelationship(PublicProfileSummary summary, CribbageEntities context, int viewerAccountId, int targetAccountId)
        {
            user_block blockEntity = context.user_block.FirstOrDefault(blockRow =>
                blockRow.blocker_account_id == viewerAccountId && blockRow.blocked_account_id == targetAccountId);
            friendship friendshipEntity = context.friendship.FirstOrDefault(friendRow =>
                (friendRow.requester_account_id == viewerAccountId && friendRow.addressee_account_id == targetAccountId)
                || (friendRow.requester_account_id == targetAccountId && friendRow.addressee_account_id == viewerAccountId));
            summary.PendingRequestId = NoPendingRequestId;
            if (blockEntity != null)
            {
                summary.RelationshipStatus = RelationshipStatus.Blocked;
            }
            else if (friendshipEntity == null)
            {
                summary.RelationshipStatus = RelationshipStatus.None;
            }
            else if (friendshipEntity.status == FriendshipStatus.Accepted)
            {
                summary.RelationshipStatus = RelationshipStatus.Friend;
            }
            else if (friendshipEntity.status == FriendshipStatus.Pending && friendshipEntity.requester_account_id == viewerAccountId)
            {
                summary.RelationshipStatus = RelationshipStatus.RequestSent;
                summary.PendingRequestId = friendshipEntity.friendship_id;
            }
            else if (friendshipEntity.status == FriendshipStatus.Pending && friendshipEntity.requester_account_id == targetAccountId)
            {
                summary.RelationshipStatus = RelationshipStatus.RequestReceived;
                summary.PendingRequestId = friendshipEntity.friendship_id;
            }
            else
            {
                summary.RelationshipStatus = RelationshipStatus.None;
            }
        }
    }
}
