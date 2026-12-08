using System;
using System.Collections.Generic;
using CribbageRoyale.Server.Timing;

namespace CribbageRoyale.Server.Registration
{
    public class VerificationCodeLimiter : IVerificationCodeLimiter
    {
        private const int MaximumFailedAttempts = 5;
        private const int MinimumSecondsBetweenRequests = 60;

        private readonly Dictionary<Tuple<int, string>, DateTime> _lastRequests =
            new Dictionary<Tuple<int, string>, DateTime>();

        private readonly Dictionary<Tuple<int, string>, int> _failedAttempts =
            new Dictionary<Tuple<int, string>, int>();

        private readonly object _syncRoot = new object();

        private readonly IClock _clock;

        public VerificationCodeLimiter(IClock clock)
        {
            _clock = clock;
        }

        public bool RegisterCodeRequest(int accountId, string purpose)
        {
            Tuple<int, string> key = Tuple.Create(accountId, purpose);
            DateTime now = _clock.UtcNow;
            bool isAccepted = false;

            lock (_syncRoot)
            {
                if (HasWaitedEnough(key, now))
                {
                    _lastRequests[key] = now;
                    _failedAttempts.Remove(key);
                    isAccepted = true;
                }
            }

            return isAccepted;
        }

        public bool RegisterFailedAttempt(int accountId, string purpose)
        {
            Tuple<int, string> key = Tuple.Create(accountId, purpose);
            bool isLimitReached = false;

            lock (_syncRoot)
            {
                int attempts;
                _failedAttempts.TryGetValue(key, out attempts);
                attempts++;

                if (attempts >= MaximumFailedAttempts)
                {
                    _failedAttempts.Remove(key);
                    isLimitReached = true;
                }
                else
                {
                    _failedAttempts[key] = attempts;
                }
            }

            return isLimitReached;
        }

        public void ClearFailedAttempts(int accountId, string purpose)
        {
            lock (_syncRoot)
            {
                _failedAttempts.Remove(Tuple.Create(accountId, purpose));
            }
        }

        private bool HasWaitedEnough(Tuple<int, string> key, DateTime now)
        {
            DateTime lastRequest;
            bool hasWaitedEnough = true;

            if (_lastRequests.TryGetValue(key, out lastRequest))
            {
                hasWaitedEnough = now - lastRequest >= TimeSpan.FromSeconds(MinimumSecondsBetweenRequests);
            }

            return hasWaitedEnough;
        }
    }
}
