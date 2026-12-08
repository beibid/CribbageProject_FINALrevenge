using System;
using cribbage_Royale_DataAccess.DataAccess;
using cribbage_Royale_DataAccess.Models;
using CribbageRoyale.Contracts.DataContracts;

namespace CribbageRoyale.Server.Projection
{
    public static class RecordProjection
    {
        public static AccountReference BuildAccount(PlayerRecord record)
        {
            AccountReference account = new AccountReference();
            account.AccountId = record.AccountId;
            account.UserName = record.UserName;
            account.DisplayName = record.DisplayName;

            return account;
        }

        public static PublicProfile BuildPublicProfile(PublicProfileSummary summary)
        {
            AccountReference account = new AccountReference();
            account.AccountId = summary.AccountId;
            account.UserName = summary.Username;
            account.DisplayName = summary.DisplayName;

            PublicProfile profile = new PublicProfile();
            profile.Account = account;
            profile.RegisteredAtUtc = ToUtc(summary.RegistrationDate);
            profile.MatchesPlayed = summary.MatchesPlayed;
            profile.Wins = summary.Wins;
            profile.WinPercentage = summary.WinPercentage;
            profile.SkillLevel = summary.SkillLevel;
            profile.Relationship = ToRelationshipKind(summary.RelationshipStatus);
            profile.PendingRequestId = summary.PendingRequestId;

            return profile;
        }

        public static BlockedPlayer BuildBlockedPlayer(BlockedPlayerSummary summary)
        {
            AccountReference account = new AccountReference();
            account.AccountId = summary.AccountId;
            account.UserName = summary.Username;
            account.DisplayName = summary.DisplayName;

            BlockedPlayer blockedPlayer = new BlockedPlayer();
            blockedPlayer.Account = account;
            blockedPlayer.BlockedAtUtc = ToUtc(summary.BlockDate);

            return blockedPlayer;
        }

        public static DateTime ToUtc(DateTime? localDate)
        {
            DateTime utcDate = DateTime.MinValue;

            if (localDate.HasValue)
            {
                utcDate = localDate.Value.ToUniversalTime();
            }

            return utcDate;
        }

        private static RelationshipKind ToRelationshipKind(string relationshipStatus)
        {
            RelationshipKind relationship = RelationshipKind.None;

            if (relationshipStatus == RelationshipStatus.Friend)
            {
                relationship = RelationshipKind.Friend;
            }
            else if (relationshipStatus == RelationshipStatus.RequestSent)
            {
                relationship = RelationshipKind.RequestSent;
            }
            else if (relationshipStatus == RelationshipStatus.RequestReceived)
            {
                relationship = RelationshipKind.RequestReceived;
            }
            else if (relationshipStatus == RelationshipStatus.Blocked)
            {
                relationship = RelationshipKind.Blocked;
            }

            return relationship;
        }
    }
}