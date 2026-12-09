using System.Collections.Concurrent;

namespace UserAuthPortal.Api.Services;

public sealed class LoginAttemptTracker
{
    public const int MaxAllowedFailuresBeforeLock = 3;

    private readonly ConcurrentDictionary<string, int> _failedCounts = new(StringComparer.Ordinal);

    public int GetFailedCount(string sessionId) =>
        _failedCounts.GetValueOrDefault(NormalizeSessionId(sessionId), 0);

    public bool IsLocked(string sessionId) =>
        GetFailedCount(sessionId) > MaxAllowedFailuresBeforeLock;

    public int RecordFailure(string sessionId) =>
        _failedCounts.AddOrUpdate(NormalizeSessionId(sessionId), 1, static (_, current) => current + 1);

    public void Reset(string sessionId) =>
        _failedCounts.TryRemove(NormalizeSessionId(sessionId), out _);

    private static string NormalizeSessionId(string sessionId) =>
        string.IsNullOrWhiteSpace(sessionId) ? "default" : sessionId.Trim();
}
