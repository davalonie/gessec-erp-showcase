using Centralita.ApiClient;

namespace centralita.Web.Auth;

public sealed class FixedBackendEndpointProvider(IConfiguration configuration) : IBackendEndpointProvider
{
    public Uri BaseUri { get; } = new(configuration["Backend:BaseUrl"]
        ?? throw new InvalidOperationException("Falta Backend:BaseUrl."));
    public CancellationToken SessionCancellation => CancellationToken.None;
}
