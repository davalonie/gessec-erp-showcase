using Centralita.ApiClient;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace centralita.Web.Health;

public sealed class BackendReadinessHealthCheck(IHttpClientFactory clients,IBackendEndpointProvider endpoint) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,CancellationToken cancellationToken=default)
    {
        try
        {
            Uri uri=new(endpoint.BaseUri,"/actuator/health/readiness");using HttpRequestMessage request=new(HttpMethod.Get,uri);
            using CancellationTokenSource timeout=CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);timeout.CancelAfter(TimeSpan.FromSeconds(3));
            using HttpResponseMessage response=await clients.CreateClient("backend-health").SendAsync(request,HttpCompletionOption.ResponseHeadersRead,timeout.Token);
            return response.IsSuccessStatusCode?HealthCheckResult.Healthy():HealthCheckResult.Unhealthy($"Backend HTTP {(int)response.StatusCode}");
        }
        catch(Exception ex) when(ex is not OperationCanceledException||!cancellationToken.IsCancellationRequested){return HealthCheckResult.Unhealthy("Backend no disponible",ex);}
    }
}
