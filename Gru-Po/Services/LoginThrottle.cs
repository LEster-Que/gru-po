namespace gru_po.Services
{
    // Locks an email out for a few minutes after too many wrong passwords (in memory)
    public class LoginThrottle
    {
        private const int MaxFailures = 5;
        private static readonly TimeSpan LockFor = TimeSpan.FromMinutes(5);

        private readonly Dictionary<string, (int Failures, DateTime? LockedUntil)> _state = new();
        private readonly object _lock = new();

        public bool IsLocked(string email, out TimeSpan remaining)
        {
            lock (_lock)
            {
                remaining = TimeSpan.Zero;
                if (!_state.TryGetValue(email, out var s) || s.LockedUntil is not DateTime until) return false;

                if (until <= DateTime.Now)
                {
                    _state.Remove(email);
                    return false;
                }
                remaining = until - DateTime.Now;
                return true;
            }
        }

        public void RecordFailure(string email)
        {
            lock (_lock)
            {
                _state.TryGetValue(email, out var s);
                var failures = s.Failures + 1;
                _state[email] = failures >= MaxFailures
                    ? (0, DateTime.Now + LockFor)
                    : (failures, null);
            }
        }

        public void Reset(string email)
        {
            lock (_lock) _state.Remove(email);
        }
    }
}
