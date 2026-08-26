using System.Net.Http.Json;
using Centralita.Shared.Informes;

namespace Centralita.ApiClient;

public sealed class InformesApiClient(IApiRequestSender sender, TimeProvider timeProvider)
{
    public async Task<List<InformeListadoDto>> GetListAsync(CancellationToken cancellationToken=default)=>
        (await GetAsync<InformeListadoResponse>("informes",cancellationToken))?.Informes??[];

    public async Task<InformeGeneradoResponse?> GenerateWeeklyAsync(string? from,string? to,string key,CancellationToken cancellationToken=default)
    {
        string uri="informes/semanal?semana=actual";
        if(!string.IsNullOrWhiteSpace(from)&&!string.IsNullOrWhiteSpace(to))uri=$"informes/semanal?desde={Uri.EscapeDataString(from)}&hasta={Uri.EscapeDataString(to)}";
        using HttpRequestMessage req=new(HttpMethod.Post,uri);req.Headers.TryAddWithoutValidation("Idempotency-Key",key);
        using HttpResponseMessage res=await sender.SendAsync(req,cancellationToken);await ApiRequestSender.EnsureSuccessAsync(res,cancellationToken);
        InformeTrabajoResponse? job=await res.Content.ReadFromJsonAsync<InformeTrabajoResponse>(JsonDefaults.Options,cancellationToken);
        if(string.IsNullOrWhiteSpace(job?.Id))return null;
        string jobId=job.Id;
        using CancellationTokenSource timeout=CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);timeout.CancelAfter(TimeSpan.FromMinutes(2));
        using PeriodicTimer timer=new(TimeSpan.FromSeconds(1),timeProvider);
        while(await timer.WaitForNextTickAsync(timeout.Token))
        {
            job=await GetAsync<InformeTrabajoResponse>($"informes/trabajos/{Uri.EscapeDataString(jobId)}",timeout.Token);
            if(job?.Estado=="COMPLETADO")return job.Resultado;
            if(job?.Estado=="ERROR")throw new InvalidOperationException(job.Mensaje??"No se pudo generar el informe.");
        }
        throw new TimeoutException("El informe sigue procesándose; inténtalo de nuevo más tarde.");
    }

    public async Task<HttpResponseMessage> OpenDownloadAsync(string filename,CancellationToken cancellationToken=default)
    {
        string safe=Path.GetFileName(filename);if(!string.Equals(safe,filename,StringComparison.Ordinal))throw new ArgumentException("Nombre de informe no válido.",nameof(filename));
        using HttpRequestMessage req=new(HttpMethod.Get,$"informes/descargar/{Uri.EscapeDataString(safe)}");
        HttpResponseMessage res=await sender.SendAsync(req,cancellationToken);try{await ApiRequestSender.EnsureSuccessAsync(res,cancellationToken);return res;}catch{res.Dispose();throw;}
    }
    private async Task<T?> GetAsync<T>(string uri,CancellationToken ct){using HttpRequestMessage req=new(HttpMethod.Get,uri);using HttpResponseMessage res=await sender.SendAsync(req,ct);await ApiRequestSender.EnsureSuccessAsync(res,ct);return await res.Content.ReadFromJsonAsync<T>(JsonDefaults.Options,ct);}
}
