using System.Net;
using System.Net.Http.Json;
using Centralita.Shared.Auth;

namespace Centralita.ApiClient;

public sealed class AuthApiClient(IApiRequestSender sender)
{
    public async Task<ResultadoLogin> LoginAsync(string username, string password, CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = new(HttpMethod.Post, "auth/login")
        {
            Content = JsonContent.Create(new LoginRequest(username, password), options: JsonDefaults.Options)
        };
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            throw new ApiException(new ApiProblem(response.StatusCode, "Credenciales no válidas", "Usuario o contraseña incorrectos.", null, new Dictionary<string, string[]>()));
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
        LoginResponse? body = await response.Content.ReadFromJsonAsync<LoginResponse>(JsonDefaults.Options, cancellationToken);
        if (string.IsNullOrWhiteSpace(body?.Token))
            throw new ApiException(new ApiProblem(response.StatusCode, "Respuesta no válida", "La respuesta no contenía un token.", null, new Dictionary<string, string[]>()));
        return new ResultadoLogin(body.Token, body.CambiarContrasena);
    }

    public async Task ChangePasswordAsync(string password, CancellationToken cancellationToken = default) =>
        await PostWithoutResponseAsync("auth/change-password", new ChangePasswordRequest(password), cancellationToken);

    public async Task LogoutAsync(CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = new(HttpMethod.Post, "auth/logout");
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        if (response.StatusCode != HttpStatusCode.Unauthorized)
            await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
    }

    private async Task PostWithoutResponseAsync<T>(string uri, T body, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(HttpMethod.Post, uri)
        {
            Content = JsonContent.Create(body, options: JsonDefaults.Options)
        };
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
    }
}
