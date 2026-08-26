using Centralita.ApiClient;

namespace centralita.Web.Reports;

public static class ReportEndpoints
{
    public static void MapReportDownloads(this WebApplication app) =>
        app.MapGet("/web/informes/descargar/{filename}", DownloadAsync).RequireAuthorization("Centralita");

    private static async Task DownloadAsync(string filename, InformesApiClient api, HttpContext context,
        CancellationToken cancellationToken)
    {
        string safe = Path.GetFileName(filename);
        if (!string.Equals(safe, filename, StringComparison.Ordinal))
        { context.Response.StatusCode = StatusCodes.Status400BadRequest; return; }
        using HttpResponseMessage upstream = await api.OpenDownloadAsync(safe, cancellationToken);
        context.Response.StatusCode = StatusCodes.Status200OK;
        context.Response.ContentType = upstream.Content.Headers.ContentType?.ToString() ?? "application/pdf";
        context.Response.Headers.ContentDisposition = $"attachment; filename*=UTF-8''{Uri.EscapeDataString(safe)}";
        if (upstream.Content.Headers.ContentLength is long length) context.Response.ContentLength = length;
        await using Stream source = await upstream.Content.ReadAsStreamAsync(cancellationToken);
        await source.CopyToAsync(context.Response.Body, cancellationToken);
    }
}
