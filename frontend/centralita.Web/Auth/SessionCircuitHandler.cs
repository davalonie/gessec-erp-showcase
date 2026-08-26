using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;

namespace centralita.Web.Auth;

public sealed class SessionCircuitHandler(
    AuthenticationStateProvider authenticationStateProvider,
    WebAccessTokenProvider tokenProvider) : CircuitHandler
{
    public override async Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        AuthenticationState state = await authenticationStateProvider.GetAuthenticationStateAsync();
        tokenProvider.SetCircuitSession(state.User.FindFirstValue(AuthConstants.SessionIdClaim), circuit.Id);
    }

    public override Task OnCircuitClosedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        tokenProvider.SetCircuitSession(null);
        return Task.CompletedTask;
    }
}
