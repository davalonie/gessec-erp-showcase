using System.Collections.Concurrent;

namespace centralita.Web.Auth;

public sealed class WebSessionRegistry(TimeProvider? clock=null)
{
    private readonly TimeProvider _clock=clock??TimeProvider.System;
    private readonly ConcurrentDictionary<string, Entry> _sessions = new();
    public int Count=>_sessions.Count;

    public void Store(string sessionId, string token, DateTimeOffset expiresUtc) =>
        _sessions[sessionId] = new Entry(token, expiresUtc);

    public string? GetToken(string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId) || !_sessions.TryGetValue(sessionId, out Entry? entry))
            return null;
        if (entry.ExpiresUtc <= _clock.GetUtcNow())
        {
            _sessions.TryRemove(sessionId, out _);
            return null;
        }
        return entry.Token;
    }

    public void Remove(string? sessionId)
    {
        if (!string.IsNullOrWhiteSpace(sessionId)) _sessions.TryRemove(sessionId, out _);
    }

    private sealed record Entry(string Token, DateTimeOffset ExpiresUtc);
}
