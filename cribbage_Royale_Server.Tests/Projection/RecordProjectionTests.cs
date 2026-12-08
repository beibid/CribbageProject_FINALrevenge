using System;
using cribbage_Royale_DataAccess.DataAccess;
using cribbage_Royale_DataAccess.Models;
using CribbageRoyale.Contracts.DataContracts;
using CribbageRoyale.Server.Projection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CribbageRoyale.Server.Tests.Projection
{
    [TestClass]
    public class RecordProjectionTests
    {
        private const int TargetAccountId = 7;
        private const string TargetUserName = "rival01";
        private const string TargetDisplayName = "Rival";
        private const long PendingRequestId = 55;
        private const string UnknownRelationshipStatus = "UNKNOWN";
        private const int BlockYear = 2026;
        private const int BlockMonth = 3;
        private const int BlockDay = 14;

        [TestMethod]
        public void BuildBlockedPlayer_Summary_CopiesAccountAndConvertsDateToUtc()
        {
            DateTime blockDate = new DateTime(BlockYear, BlockMonth, BlockDay, 0, 0, 0, DateTimeKind.Local);
            BlockedPlayerSummary summary = new BlockedPlayerSummary();
            summary.AccountId = TargetAccountId;
            summary.Username = TargetUserName;
            summary.DisplayName = TargetDisplayName;
            summary.BlockDate = blockDate;

            BlockedPlayer blockedPlayer = RecordProjection.BuildBlockedPlayer(summary);

            Assert.AreEqual(TargetAccountId, blockedPlayer.Account.AccountId);
            Assert.AreEqual(TargetUserName, blockedPlayer.Account.UserName);
            Assert.AreEqual(TargetDisplayName, blockedPlayer.Account.DisplayName);
            Assert.AreEqual(blockDate.ToUniversalTime(), blockedPlayer.BlockedAtUtc);
        }

        [TestMethod]
        public void BuildPublicProfile_Summary_CopiesAccount()
        {
            PublicProfile profile = RecordProjection.BuildPublicProfile(BuildSummary(RelationshipStatus.None));

            Assert.AreEqual(TargetAccountId, profile.Account.AccountId);
            Assert.AreEqual(TargetUserName, profile.Account.UserName);
            Assert.AreEqual(TargetDisplayName, profile.Account.DisplayName);
        }

        [TestMethod]
        public void BuildPublicProfile_Summary_CopiesPendingRequestId()
        {
            PublicProfile profile = RecordProjection.BuildPublicProfile(BuildSummary(RelationshipStatus.RequestReceived));

            Assert.AreEqual(PendingRequestId, profile.PendingRequestId);
        }

        [TestMethod]
        public void BuildPublicProfile_FriendStatus_ReturnsFriend()
        {
            PublicProfile profile = RecordProjection.BuildPublicProfile(BuildSummary(RelationshipStatus.Friend));

            Assert.AreEqual(RelationshipKind.Friend, profile.Relationship);
        }

        [TestMethod]
        public void BuildPublicProfile_RequestSentStatus_ReturnsRequestSent()
        {
            PublicProfile profile = RecordProjection.BuildPublicProfile(BuildSummary(RelationshipStatus.RequestSent));

            Assert.AreEqual(RelationshipKind.RequestSent, profile.Relationship);
        }

        [TestMethod]
        public void BuildPublicProfile_RequestReceivedStatus_ReturnsRequestReceived()
        {
            PublicProfile profile = RecordProjection.BuildPublicProfile(BuildSummary(RelationshipStatus.RequestReceived));

            Assert.AreEqual(RelationshipKind.RequestReceived, profile.Relationship);
        }

        [TestMethod]
        public void BuildPublicProfile_BlockedStatus_ReturnsBlocked()
        {
            PublicProfile profile = RecordProjection.BuildPublicProfile(BuildSummary(RelationshipStatus.Blocked));

            Assert.AreEqual(RelationshipKind.Blocked, profile.Relationship);
        }

        [TestMethod]
        public void BuildPublicProfile_UnknownStatus_ReturnsNone()
        {
            PublicProfile profile = RecordProjection.BuildPublicProfile(BuildSummary(UnknownRelationshipStatus));

            Assert.AreEqual(RelationshipKind.None, profile.Relationship);
        }

        private static PublicProfileSummary BuildSummary(string relationshipStatus)
        {
            PublicProfileSummary summary = new PublicProfileSummary();
            summary.AccountId = TargetAccountId;
            summary.Username = TargetUserName;
            summary.DisplayName = TargetDisplayName;
            summary.RelationshipStatus = relationshipStatus;
            summary.PendingRequestId = PendingRequestId;

            return summary;
        }
    }
}
