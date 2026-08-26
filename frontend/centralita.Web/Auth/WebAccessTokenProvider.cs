using System.Security.Claims;
using Centralita.ApiClient;

namespace centralita.Web.Auth;

public sealed class WebAccessTokenProvider(
    IHttpContextAccessor httpContextAccessor,
    WebSessionRegistry sessions) : IAccessTokenProvider
{
    private string? _circuitSessionId;
    public string? SessionId => _circuitSessionId ?? httpContextAccessor.HttpContext?.User.FindFirstValue(AuthConstants.SessionIdClaim);
    public string? CircuitId { get; private set; }

    public string? AccessToken => sessions.GetToken(
        _circuitSessionId ?? httpContextAccessor.HttpContext?.User.FindFirstValue(AuthConstants.SessionIdClaim));

    public void SetCircuitSession(string? sessionId, string? circuitId = null) { _circuitSessionId = sessionId; CircuitId = circuitId; }
}
