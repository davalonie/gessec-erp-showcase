using System.Security.Claims;
using System.Text;
using centralita.Web.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Xunit;
using centralita.Web.Realtime;

namespace centralita.Web.Tests;

public sealed class SessionSecurityTests
{
    [Fact]
    public void Registry_aisla_tokens_y_elimina_sesion()
    {
        WebSessionRegistry registry = new();
        registry.Store("one", "token-one", DateTimeOffset.UtcNow.AddHours(1));
        registry.Store("two", "token-two", DateTimeOffset.UtcNow.AddHours(1));
        Assert.Equal("token-one", registry.GetToken("one"));
        Assert.Equal("token-two", registry.GetToken("two"));
        registry.Remove("one");
        Assert.Null(registry.GetToken("one"));
        Assert.Equal("token-two", registry.GetToken("two"));
    }

    [Fact]
    public void Registry_no_devuelve_tokens_caducados()
    {
        WebSessionRegistry registry = new();
        registry.Store("expired", "secret", DateTimeOffset.UtcNow.AddSeconds(-1));
        Assert.Null(registry.GetToken("expired"));
    }

    [Fact]
    public async Task Ticket_store_descarta_ticket_caducado()
    {
        InMemoryTicketStore store = new();
        ClaimsPrincipal principal = new(new ClaimsIdentity([new Claim(ClaimTypes.Name, "ana")], "cookie"));
        AuthenticationTicket ticket = new(principal,
            new AuthenticationProperties { ExpiresUtc = DateTimeOffset.UtcNow.AddSeconds(-1) },
            CookieAuthenticationDefaults.AuthenticationScheme);
        string key = await store.StoreAsync(ticket);
        Assert.Null(await store.RetrieveAsync(key));
    }

    [Fact]
    public void Jwt_reader_extrae_usuario_rol_y_expiracion()
    {
        long exp = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds();
        string token = $"e30.{Encode($"{{\"sub\":\"ana\",\"rol\":\"ROLE_OPERADOR\",\"exp\":{exp}}}")}.signature";
        JwtPayload payload = JwtPayloadReader.Read(token);
        Assert.Equal("ana", payload.Subject);
        Assert.Equal("ROLE_OPERADOR", payload.Role);
        Assert.Equal(exp, payload.ExpiresUtc.ToUnixTimeSeconds());
    }

    [Theory]
    [InlineData(AuthConstants.AdminRole, true)]
    [InlineData(AuthConstants.OperatorRole, true)]
    [InlineData(AuthConstants.SecurityChiefRole, true)]
    [InlineData(AuthConstants.DemoRole, true)]
    [InlineData("ROLE_RRHH", false)]
    [InlineData("ROLE_VIGILANTE", false)]
    public void Acceso_a_centralita_admite_solo_roles_operativos(string role, bool expected)
    {
        Assert.Equal(expected, AuthConstants.CanAccessCentralita(role));
    }

    [Fact]
    public void La_pestana_mas_reciente_obtiene_el_lease_de_tiempo_real()
    {
        RealtimeLeaseRegistry registry=new();using RealtimeLeaseRegistry.Lease first=registry.Acquire("session","circuit-one");
        Assert.False(first.Lost.IsCancellationRequested);using RealtimeLeaseRegistry.Lease second=registry.Acquire("session","circuit-two");
        Assert.True(first.Lost.IsCancellationRequested);Assert.False(second.Lost.IsCancellationRequested);
    }

    private static string Encode(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value))
        .TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
