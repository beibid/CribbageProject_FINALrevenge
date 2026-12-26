using System;
using System.Data.Entity;
using System.Linq;
using cribbage_Royale_DataAccess.Models;

namespace cribbage_Royale_DataAccess.DataAccess
{
    public class UserRepository : IUserRepository
    {
        private const int MaximumFailedAttempts = 5;
        private const int LockoutMinutes = 15;
        private const int UnknownAccountId = 0;
        private const string PendingVerificationStatus = "PENDING_VERIFICATION";
        private const string DefaultAvatar = "default_avatar";
        private const string DefaultLanguage = "es-MX";
        private const string DefaultColorBlindMode = "DISABLED";
        private const byte DefaultMusicVolume = 70;
        private const byte DefaultEffectsVolume = 80;
        private const short InitialSkillLevel = 1000;
        private const string CredentialsQueryFailureMessage = "The user credentials could not be queried.";
        private const string FailedAttemptUpdateFailureMessage = "The failed attempt could not be registered.";
        private const string SuccessfulAccessUpdateFailureMessage = "The successful access could not be registered.";
        private const string ProfileQueryFailureMessage = "The profile could not be queried.";
        private const string ProfileUpdateFailureMessage = "The profile could not be updated.";
        private const string PasswordUpdateFailureMessage = "The password could not be updated.";
        private const string RegistrationFailureMessage = "The account could not be registered.";
        private const string AccountIdQueryFailureMessage = "The account id could not be queried.";
        private const string AccountStatusQueryFailureMessage = "The account status could not be queried.";
        private const string AccountDeletionFailureMessage = "The account could not be deleted.";

        public RegistrationOutcome RegisterAccount(string username, string email, string password)
        {
            return DatabaseOperation.Run(
                context => CreateAccount(context, username, email, password),
                RegistrationFailureMessage);
        }

        public int GetUserId(string email)
        {
            return DatabaseOperation.Run(context => QueryUserId(context, email), AccountIdQueryFailureMessage);
        }

        public string GetAccountStatus(int accountId)
        {
            return DatabaseOperation.Run(
                context => QueryAccountStatus(context, accountId),
                AccountStatusQueryFailureMessage);
        }

        public UserCredentials FindCredentials(string userNameOrEmail)
        {
            return DatabaseOperation.Run(
                context => BuildCredentials(context, userNameOrEmail),
                CredentialsQueryFailureMessage);
        }

        public void RegisterFailedAttempt(int accountId)
        {
            DatabaseOperation.Run(
                context => ApplyFailedAttempt(context, accountId),
                FailedAttemptUpdateFailureMessage);
        }

        public void RegisterSuccessfulAccess(int accountId)
        {
            DatabaseOperation.Run(
                context => ApplySuccessfulAccess(context, accountId),
                SuccessfulAccessUpdateFailureMessage);
        }

        public ProfileRecord GetOwnProfile(int accountId)
        {
            return DatabaseOperation.Run(context => QueryOwnProfile(context, accountId), ProfileQueryFailureMessage);
        }

        public void UpdateDisplayName(int accountId, string displayName)
        {
            DatabaseOperation.Run(
                context => SaveDisplayName(context, accountId, displayName),
                ProfileUpdateFailureMessage);
        }

        public bool ChangePassword(int accountId, string currentPassword, string newPassword)
        {
            return DatabaseOperation.Run(
                context => SavePassword(context, accountId, currentPassword, newPassword),
                PasswordUpdateFailureMessage);
        }

        public void UpdateAvatar(int accountId, byte[] image)
        {
            DatabaseOperation.Run(context => SaveAvatar(context, accountId, image), ProfileUpdateFailureMessage);
        }

        public bool DeleteAccount(int accountId, string password)
        {
            return DatabaseOperation.Run(
                context => DeleteVerifiedAccount(context, accountId, password),
                AccountDeletionFailureMessage);
        }

        private int QueryUserId(CribbageEntities context, string email)
        {
            int userId = UnknownAccountId;
            account account = context.account.FirstOrDefault(user => user.email == email);

            if (account != null)
            {
                userId = account.account_id;
            }

            return userId;
        }

        private string QueryAccountStatus(CribbageEntities context, int accountId)
        {
            string status = string.Empty;
            account account = context.account.FirstOrDefault(user => user.account_id == accountId);

            if (account != null)
            {
                status = account.account_status;
            }

            return status;
        }

        private ProfileRecord QueryOwnProfile(CribbageEntities context, int accountId)
        {
            ProfileRecord record = new ProfileRecord();
            account account = context.account.FirstOrDefault(user => user.account_id == accountId);
            player_profile profile = context.player_profile.FirstOrDefault(item => item.account_id == accountId);

            if (account != null && profile != null)
            {
                FillProfileRecord(record, account, profile);
            }

            return record;
        }

        private void SaveDisplayName(CribbageEntities context, int accountId, string displayName)
        {
            player_profile profile = context.player_profile.FirstOrDefault(item => item.account_id == accountId);

            if (profile != null)
            {
                profile.display_name = displayName;
                context.SaveChanges();
            }
        }

        private bool SavePassword(CribbageEntities context, int accountId, string currentPassword, string newPassword)
        {
            bool isChanged = false;
            account account = context.account.FirstOrDefault(user => user.account_id == accountId);

            if (account != null && IsPasswordCorrect(currentPassword, account.password_hash))
            {
                account.password_hash = BCrypt.Net.BCrypt.HashPassword(newPassword);
                context.SaveChanges();
                isChanged = true;
            }

            return isChanged;
        }

        private void SaveAvatar(CribbageEntities context, int accountId, byte[] image)
        {
            player_profile profile = context.player_profile.FirstOrDefault(item => item.account_id == accountId);

            if (profile != null)
            {
                profile.avatar_image = image;
                context.SaveChanges();
            }
        }

        private bool DeleteVerifiedAccount(CribbageEntities context, int accountId, string password)
        {
            bool isDeleted = false;
            account account = context.account.FirstOrDefault(user => user.account_id == accountId);

            if (account != null && IsPasswordCorrect(password, account.password_hash))
            {
                MarkAccountAsDeleted(context, account);
                isDeleted = true;
            }

            return isDeleted;
        }

        private void MarkAccountAsDeleted(CribbageEntities context, account account)
        {
            int accountId = account.account_id;

            context.friendship.RemoveRange(context.friendship.Where(friendship =>
                friendship.requester_account_id == accountId || friendship.addressee_account_id == accountId));

            account.account_status = AccountStatus.Deleted;
            account.email = null;
            account.pending_email = null;
            context.SaveChanges();
        }

        private UserCredentials BuildCredentials(CribbageEntities context, string userNameOrEmail)
        {
            UserCredentials credentials = null;

            account account = context.account.FirstOrDefault(
                user => user.username == userNameOrEmail || user.email == userNameOrEmail);

            if (account != null)
            {
                int accountId = account.account_id;
                player_profile profile = context.player_profile.FirstOrDefault(
                    record => record.account_id == accountId);
                player_settings settings = context.player_settings.FirstOrDefault(
                    record => record.account_id == accountId);

                credentials = new UserCredentials
                {
                    AccountId = accountId,
                    DisplayName = ResolveDisplayName(account, profile),
                    Email = account.email,
                    PreferredLocaleCode = ResolveLocaleCode(settings),
                    PasswordHash = account.password_hash,
                    Status = account.account_status,
                    LockoutEndDate = account.lockout_ends_at
                };
            }

            return credentials;
        }

        private string ResolveDisplayName(account account, player_profile profile)
        {
            string displayName = account.username;

            if (profile != null)
            {
                displayName = profile.display_name;
            }

            return displayName;
        }

        private string ResolveLocaleCode(player_settings settings)
        {
            string localeCode = DefaultLanguage;

            if (settings != null)
            {
                localeCode = settings.language;
            }

            return localeCode;
        }

        private void FillProfileRecord(ProfileRecord record, account account, player_profile profile)
        {
            record.UserName = account.username;
            record.Email = account.email;
            record.RegisteredAt = account.registered_at;
            record.DisplayName = profile.display_name;
            record.MatchesPlayed = profile.matches_played;
            record.Wins = profile.wins;
            record.Losses = profile.losses;
            record.CurrentStreak = profile.current_streak;

            if (profile.avatar_image != null)
            {
                record.AvatarImage = profile.avatar_image;
            }
        }

        private bool IsPasswordCorrect(string password, string storedHash)
        {
            bool isCorrect = false;

            if (!string.IsNullOrWhiteSpace(storedHash))
            {
                isCorrect = BCrypt.Net.BCrypt.Verify(password, storedHash);
            }

            return isCorrect;
        }

        private void ApplyFailedAttempt(CribbageEntities context, int accountId)
        {
            account account = context.account.FirstOrDefault(user => user.account_id == accountId);

            if (account != null)
            {
                account.failed_attempts = (byte)(account.failed_attempts + 1);

                if (account.failed_attempts >= MaximumFailedAttempts)
                {
                    account.failed_attempts = 0;
                    account.lockout_ends_at = DateTime.Now.AddMinutes(LockoutMinutes);
                }

                context.SaveChanges();
            }
        }

        private void ApplySuccessfulAccess(CribbageEntities context, int accountId)
        {
            account account = context.account.FirstOrDefault(user => user.account_id == accountId);

            if (account != null)
            {
                account.failed_attempts = 0;
                account.lockout_ends_at = null;
                context.SaveChanges();
            }
        }

        private RegistrationOutcome CreateAccount(
            CribbageEntities context, string username, string email, string password)
        {
            RegistrationOutcome outcome;

            if (IsUsernameTaken(context, username))
            {
                outcome = RegistrationOutcome.UsernameAlreadyTaken;
            }
            else
            {
                outcome = EvaluateEmailAvailability(context, username, email, password);
            }

            return outcome;
        }

        private bool IsUsernameTaken(CribbageEntities context, string username)
        {
            return context.account.Any(user => user.username == username);
        }

        private RegistrationOutcome EvaluateEmailAvailability(
            CribbageEntities context, string username, string email, string password)
        {
            RegistrationOutcome outcome;

            account existingAccount = context.account.FirstOrDefault(user => user.email == email);

            if (existingAccount == null)
            {
                outcome = SaveNewAccount(context, username, email, password);
            }
            else if (existingAccount.account_status == PendingVerificationStatus)
            {
                outcome = RegistrationOutcome.EmailPendingVerification;
            }
            else
            {
                outcome = RegistrationOutcome.EmailAlreadyRegistered;
            }

            return outcome;
        }

        private RegistrationOutcome SaveNewAccount(
            CribbageEntities context, string username, string email, string password)
        {
            using (DbContextTransaction transaction = context.Database.BeginTransaction())
            {
                account account = BuildAccount(username, email, password);
                context.account.Add(account);
                context.SaveChanges();

                context.player_profile.Add(BuildProfile(account.account_id, username));
                context.player_settings.Add(BuildSettings(account.account_id));
                context.SaveChanges();

                transaction.Commit();
            }

            return RegistrationOutcome.Success;
        }

        private account BuildAccount(string username, string email, string password)
        {
            return new account
            {
                username = username,
                email = email,
                password_hash = BCrypt.Net.BCrypt.HashPassword(password),
                account_status = PendingVerificationStatus,
                registered_at = DateTime.Now,
                failed_attempts = 0
            };
        }

        private player_profile BuildProfile(int userId, string username)
        {
            return new player_profile
            {
                account_id = userId,
                display_name = username,
                avatar = DefaultAvatar,
                is_tutorial_completed = false,
                skill_level = InitialSkillLevel,
                matches_played = 0,
                wins = 0,
                losses = 0,
                current_streak = 0
            };
        }

        private player_settings BuildSettings(int userId)
        {
            return new player_settings
            {
                account_id = userId,
                music_volume = DefaultMusicVolume,
                effects_volume = DefaultEffectsVolume,
                language = DefaultLanguage,
                color_blind_mode = DefaultColorBlindMode,
                should_show_animations = true,
                should_notify_requests = true
            };
        }
    }
}