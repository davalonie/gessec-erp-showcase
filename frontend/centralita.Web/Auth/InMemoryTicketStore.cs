using System.Collections.Concurrent;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace centralita.Web.Auth;

public sealed class InMemoryTicketStore(TimeProvider? clock=null) : ITicketStore
{
    private readonly TimeProvider _clock=clock??TimeProvider.System;
    private readonly ConcurrentDictionary<string, AuthenticationTicket> _tickets = new();
    public int Count=>_tickets.Count;

    public Task<string> StoreAsync(AuthenticationTicket ticket) =>
        StoreAsync(ticket, null, CancellationToken.None);

    public Task RenewAsync(string key, AuthenticationTicket ticket) =>
        RenewAsync(key, ticket, null, CancellationToken.None);

    public Task<AuthenticationTicket?> RetrieveAsync(string key) =>
        RetrieveAsync(key, null, CancellationToken.None);

    public Task RemoveAsync(string key) => RemoveAsync(key, null, CancellationToken.None);

    public Task<string> StoreAsync(AuthenticationTicket ticket, HttpContext? context, CancellationToken cancellationToken)
    {
        string key = Convert.ToHexString(Guid.NewGuid().ToByteArray());
        _tickets[key] = ticket;
        return Task.FromResult(key);
    }

    public Task RenewAsync(string key, AuthenticationTicket ticket, HttpContext? context, CancellationToken cancellationToken)
    {
        _tickets[key] = ticket;
        return Task.CompletedTask;
    }

    public Task<AuthenticationTicket?> RetrieveAsync(string key, HttpContext? context, CancellationToken cancellationToken)
    {
        if (!_tickets.TryGetValue(key, out AuthenticationTicket? ticket))
            return Task.FromResult<AuthenticationTicket?>(null);

        if (ticket.Properties.ExpiresUtc <= _clock.GetUtcNow())
        {
            _tickets.TryRemove(key, out _);
            return Task.FromResult<AuthenticationTicket?>(null);
        }

        return Task.FromResult<AuthenticationTicket?>(ticket);
    }

    public Task RemoveAsync(string key, HttpContext? context, CancellationToken cancellationToken)
    {
        _tickets.TryRemove(key, out _);
        return Task.CompletedTask;
    }
}
