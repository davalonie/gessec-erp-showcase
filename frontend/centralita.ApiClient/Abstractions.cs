namespace Centralita.ApiClient;

public interface IAccessTokenProvider
{
    string? AccessToken { get; }
}

public interface IBackendEndpointProvider
{
    Uri BaseUri { get; }
    CancellationToken SessionCancellation { get; }
}

public interface IApiRequestSender
{
    Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken = default);
}

public interface IApiUnauthorizedHandler { void OnUnauthorized(); }
