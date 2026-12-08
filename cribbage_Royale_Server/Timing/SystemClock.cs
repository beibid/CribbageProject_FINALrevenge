using System;

namespace CribbageRoyale.Server.Timing
{
    public class SystemClock : IClock
    {
        public DateTime UtcNow
        {
            get { return DateTime.UtcNow; }
        }
    }
}
