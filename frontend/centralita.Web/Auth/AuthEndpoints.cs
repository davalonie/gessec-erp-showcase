using System.Security.Claims;
using Centralita.ApiClient;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace centralita.Web.Auth;

public static class AuthEndpoints
{
    public static void MapCentralitaAuth(this WebApplication app)
    {
        app.MapPost("/auth/login", LoginAsync);
        app.MapPost("/auth/change-password", ChangePasswordAsync).RequireAuthorization();
        app.MapPost("/auth/logout", LogoutAsync).RequireAuthorization();
        app.MapGet("/session-expired", SessionExpiredAsync);
    }

    private static async Task<IResult> LoginAsync(
        [FromForm] LoginForm form,
        AuthApiClient authClient,
        WebSessionRegistry sessions,
        TimeProvider timeProvider,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        try
        {
            Centralita.Shared.Auth.ResultadoLogin result = await authClient.LoginAsync(form.Username, form.Password, cancellationToken);
            JwtPayload payload = JwtPayloadReader.Read(result.Token);
            if (!AuthConstants.CanAccessCentralita(payload.Role))
                return Results.LocalRedirect("/login?error=forbidden");

            string sessionId = Guid.NewGuid().ToString("N");
            DateTimeOffset maximum=timeProvider.GetUtcNow().AddHours(24);
            DateTimeOffset expires = payload.ExpiresUtc < maximum ? payload.ExpiresUtc : maximum;
            sessions.Store(sessionId, result.Token, expires);

            List<Claim> claims =
            [
                new(ClaimTypes.Name, payload.Subject),
                new(ClaimTypes.Role, payload.Role),
                new(AuthConstants.SessionIdClaim, sessionId)
            ];
            if (result.CambiarContrasena) claims.Add(new(AuthConstants.MustChangePasswordClaim, "true"));
            ClaimsPrincipal principal = new(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
            await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
                new AuthenticationProperties { IsPersistent = false, ExpiresUtc = expires, AllowRefresh = false });
            return Results.LocalRedirect(result.CambiarContrasena ? "/cambiar-contrasena" : "/centro-operativo");
        }
        catch (ApiException)
        {
            return Results.LocalRedirect("/login?error=credentials");
        }
        catch (HttpRequestException)
        {
            return Results.LocalRedirect("/login?error=backend-unavailable");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Results.LocalRedirect("/login?error=backend-unavailable");
        }
    }

    private static async Task<IResult> ChangePasswordAsync(
        [FromForm] ChangePasswordForm form, AuthApiClient authClient, HttpContext context,
        CancellationToken cancellationToken)
    {
        if (form.Password.Length is < 8 or > 72 || form.Password != form.ConfirmPassword)
            return Results.LocalRedirect("/cambiar-contrasena?error=validation");
        await authClient.ChangePasswordAsync(form.Password, cancellationToken);
        AuthenticateResult current = await context.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        ClaimsIdentity identity = new(context.User.Claims.Where(c => c.Type != AuthConstants.MustChangePasswordClaim),
            CookieAuthenticationDefaults.AuthenticationScheme, ClaimTypes.Name, ClaimTypes.Role);
        AuthenticationProperties properties = current.Properties ?? new AuthenticationProperties();
        properties.IsPersistent = false;
        properties.AllowRefresh = false;
        await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), properties);
        return Results.LocalRedirect("/centro-operativo");
    }

    private static async Task<IResult> LogoutAsync(AuthApiClient authClient, WebSessionRegistry sessions,
        HttpContext context, CancellationToken cancellationToken)
    {
        try { await authClient.LogoutAsync(cancellationToken); }
        finally
        {
            sessions.Remove(context.User.FindFirstValue(AuthConstants.SessionIdClaim));
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
        return Results.LocalRedirect("/login");
    }

    private static async Task<IResult> SessionExpiredAsync(WebSessionRegistry sessions, HttpContext context)
    {
        sessions.Remove(context.User.FindFirstValue(AuthConstants.SessionIdClaim));
        await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Results.LocalRedirect("/login?error=expired");
    }

    public sealed record LoginForm(string Username, string Password);
    public sealed record ChangePasswordForm(string Password, string ConfirmPassword);
}
