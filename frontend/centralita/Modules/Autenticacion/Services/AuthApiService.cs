using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using centralita.Core.Services;
using NewAuthApiClient = Centralita.ApiClient.AuthApiClient;
using NewApiException = Centralita.ApiClient.ApiException;

namespace centralita.Modules.Autenticacion.Services;

public sealed class LoginRequest
{
    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}

public sealed class LoginResponse
{
    public string? Token { get; set; }

    public bool CambiarContrasena { get; set; }
}

public sealed class ChangePasswordRequest
{
    public string NuevaContrasena { get; set; } = string.Empty;
}

/// <summary>Resultado del login: token + si debe cambiar la contraseña.</summary>
public sealed class ResultadoLogin
{
    public string Token { get; init; } = string.Empty;

    public bool CambiarContrasena { get; init; }
}

/// <summary>Excepción de negocio de autenticación (mensaje apto para el usuario).</summary>
public sealed class AuthException : Exception
{
    public AuthException(string mensaje) : base(mensaje)
    {
    }
}

public sealed class AuthApiService
{
    private const string LoginEndpoint = "auth/login";
    private const string LogoutEndpoint = "auth/logout";

    private readonly NewAuthApiClient _client;

    public AuthApiService(NewAuthApiClient client) => _client = client;

    /// <summary>Hace <c>POST /api/v1/auth/login</c> y devuelve el token JWT + flags.</summary>
    public async Task<ResultadoLogin> LoginAsync(string usuario, string password)
    {
        try
        {
            Centralita.Shared.Auth.ResultadoLogin result = await _client.LoginAsync(usuario, password);
            return new ResultadoLogin { Token = result.Token, CambiarContrasena = result.CambiarContrasena };
        }
        catch (NewApiException ex)
        {
            throw new AuthException(ex.Message);
        }
    }

    /// <summary>
    /// Cambia la contraseña del usuario autenticado (<c>POST /api/v1/auth/change-password</c>).
    /// Requiere que la sesión ya tenga token (va en la cabecera del cliente compartido).
    /// </summary>
    public async Task CambiarContrasenaAsync(string nuevaContrasena)
    {
        try
        {
            await _client.ChangePasswordAsync(nuevaContrasena);
        }
        catch (NewApiException ex)
        {
            throw new AuthException(ex.Message);
        }
    }

    /// <summary>
    /// Invalida en el backend todos los JWT del usuario autenticado mediante
    /// <c>POST /api/v1/auth/logout</c>. El token todavía debe estar establecido
    /// en el proveedor de sesión cuando se realiza esta llamada.
    /// </summary>
    public async Task LogoutAsync()
    {
        try
        {
            await _client.LogoutAsync();
        }
        catch (NewApiException ex)
        {
            throw new AuthException(ex.Message);
        }
    }
}
