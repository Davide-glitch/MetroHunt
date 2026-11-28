using System.Collections.Concurrent;

namespace MetroHunt.Server.Services
{
    /// <summary>
    /// Server-side pacing for work deals. The client shows a progress bar for the
    /// length of a deal before asking to be paid; this makes the server enforce the
    /// same pace, so calling the endpoint in a loop does not print money.
    /// </summary>
    public sealed class WorkDealThrottle
    {
        // Allow for timer jitter between the browser and the server.
        private static readonly TimeSpan Tolerance = TimeSpan.FromMilliseconds(250);

        private readonly ConcurrentDictionary<string, DateTimeOffset> _lastPayout = new();
        private readonly TimeProvider _time;

        public WorkDealThrottle(TimeProvider time)
        {
            _time = time;
        }

        /// <summary>
        /// Claims a payout slot for <paramref name="playerId"/> if at least
        /// <paramref name="dealLength"/> has passed since their last payout.
        /// Returns <see cref="TimeSpan.Zero"/> on success, otherwise how long to wait.
        /// </summary>
        public TimeSpan TryClaim(string playerId, TimeSpan dealLength)
        {
            var now = _time.GetUtcNow();
            while (true)
            {
                if (!_lastPayout.TryGetValue(playerId, out var last))
                {
                    if (_lastPayout.TryAdd(playerId, now)) return TimeSpan.Zero;
                    continue;
                }

                var wait = last + dealLength - Tolerance - now;
                if (wait > TimeSpan.Zero) return wait;
                if (_lastPayout.TryUpdate(playerId, now, last)) return TimeSpan.Zero;
            }
        }

        public void Forget(string playerId) => _lastPayout.TryRemove(playerId, out _);
    }
}
