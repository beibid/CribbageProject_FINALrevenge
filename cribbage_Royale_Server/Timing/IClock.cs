using System;

namespace CribbageRoyale.Server.Timing
{
    public interface IClock
    {
        DateTime UtcNow { get; }
    }
}
