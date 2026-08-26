using System;
using System.Threading;
using Centralita.ApiClient;

namespace centralita.Core.Services;

public sealed class DesktopApiContext : IAccessTokenProvider, IBackendEndpointProvider, IDisposable
{
    private CancellationTokenSource _sessionCancellation = new();
    private string? _accessToken;

    public DesktopApiContext() => ConfiguracionApp.ConfiguracionCambiada += OnConfigurationChanged;

    public string? AccessToken => Volatile.Read(ref _accessToken);
    public void SetAccessToken(string? token)=>Volatile.Write(ref _accessToken,token);

    public Uri BaseUri => Normalize(ConfiguracionApp.Cargar().ApiUrl);

    public CancellationToken SessionCancellation => _sessionCancellation.Token;

    public void CancelSessionOperations()
    {
        CancellationTokenSource previous = Interlocked.Exchange(
            ref _sessionCancellation, new CancellationTokenSource());
        previous.Cancel();
        previous.Dispose();
    }

    private void OnConfigurationChanged(ConfiguracionData _) => CancelSessionOperations();

    private static Uri Normalize(string? value)
    {
        string url = string.IsNullOrWhiteSpace(value) ? ConfiguracionApp.DefaultApiUrl : value.Trim().TrimEnd('/');
        if (!url.EndsWith("/api/v1", StringComparison.OrdinalIgnoreCase)) url += "/api/v1";
        return Uri.TryCreate(url + "/", UriKind.Absolute, out Uri? uri)
            ? uri
            : new Uri(ConfiguracionApp.DefaultApiUrl);
    }

    public void Dispose()
    {
        ConfiguracionApp.ConfiguracionCambiada -= OnConfigurationChanged;
        _sessionCancellation.Cancel();
        _sessionCancellation.Dispose();
    }
}
