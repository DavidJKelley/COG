using System.Collections.Concurrent;

namespace CogSdk.Client
{
    /// <summary>
    /// Remembers the nonces of signed requests for as long as their timestamps are acceptable, so the same signed request is
    /// only accepted once. Thread-safe; old entries are dropped as new ones arrive.
    /// </summary>
    public sealed class CogReplayGuard
    {
        private readonly ConcurrentDictionary<String, Int64> _seen = new ConcurrentDictionary<String, Int64>(StringComparer.Ordinal);
        private readonly TimeSpan _window;
        private Int64 _lastSweepMs;

        /// <summary>Creates a guard that remembers nonces for the window (twice the allowed clock skew).</summary>
        public CogReplayGuard(TimeSpan window)
        {
            _window = window <= TimeSpan.Zero ? TimeSpan.FromMinutes(10) : window;
        }

        /// <summary>Records the address and nonce; false when they were seen before.</summary>
        public Boolean TryUse(String address, String nonce, DateTimeOffset now)
        {
            Int64 nowMs = now.ToUnixTimeMilliseconds();
            Sweep(nowMs);
            return _seen.TryAdd(address + "|" + nonce, nowMs);
        }

        /// <summary>Drops entries older than the window, at most once a minute.</summary>
        private void Sweep(Int64 nowMs)
        {
            Int64 last = Interlocked.Read(ref _lastSweepMs);
            if (nowMs - last < 60_000 || Interlocked.CompareExchange(ref _lastSweepMs, nowMs, last) != last)
            {
                return;
            }
            Int64 cutoff = nowMs - (Int64)_window.TotalMilliseconds;
            foreach (KeyValuePair<String, Int64> entry in _seen)
            {
                if (entry.Value < cutoff)
                {
                    _seen.TryRemove(entry.Key, out _);
                }
            }
        }
    }
}
