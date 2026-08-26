namespace centralita.Models;

/// <summary>
/// Activación de alarma (AlarmaActivaDto del backend). Se usa tanto para el
/// payload de <c>/topic/alarmas</c> (WebSocket) como para <c>GET /alarmas_activas</c>.
/// </summary>
public class AlarmaActivaDto
{
    public long Id { get; set; }

    public AlarmaDto? Alarma { get; set; }

    public string? EstadoActivacion { get; set; }

    public string? Momento { get; set; }

    public string? UltimoDisparo { get; set; }

    public long? IncidenciaAsociadaId { get; set; }

    public string EstadoActivacionVisual =>
        centralita.Core.Services.TextosDominio.Mostrar(EstadoActivacion ?? "RECIBIDA");

    public string MomentoVisual => FormatearMomento(Momento);

    private static string FormatearMomento(string? iso)
    {
        if (string.IsNullOrWhiteSpace(iso))
        {
            return "-";
        }

        return System.DateTime.TryParse(iso, out System.DateTime fecha)
            ? fecha.ToString("dd/MM/yyyy HH:mm")
            : iso;
    }
}
