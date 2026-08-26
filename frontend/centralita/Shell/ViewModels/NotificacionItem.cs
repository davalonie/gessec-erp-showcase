using System;
using Avalonia.Media;

namespace centralita.Shell.ViewModels;

/// <summary>Aviso emergente en pantalla (p. ej. alarma activada por WebSocket).</summary>
public class NotificacionItem
{
    public Guid Id { get; } = Guid.NewGuid();

    public string Titulo { get; set; } = string.Empty;

    public string Subtitulo { get; set; } = string.Empty;

    public string Detalle { get; set; } = string.Empty;

    public string Hora { get; set; } = string.Empty;
    public string Tipo { get; set; } = "aviso";
    public DateTime Fecha { get; set; } = DateTime.Now;
    public string? Destino { get; set; }
    public long? DestinoId { get; set; }
    public bool EsNavegable => !string.IsNullOrWhiteSpace(Destino) && DestinoId.HasValue;

    public string Icono { get; set; } = "🔔";
    public IBrush Fondo { get; set; } = new SolidColorBrush(Color.Parse("#FEF2F2"));
    public IBrush Borde { get; set; } = new SolidColorBrush(Color.Parse("#FCA5A5"));
    public IBrush Acento { get; set; } = new SolidColorBrush(Color.Parse("#EF4444"));
    public IBrush Texto { get; set; } = new SolidColorBrush(Color.Parse("#991B1B"));

    public static NotificacionItem CrearExito(string titulo, string detalle) => Crear(
        titulo, detalle, "exito", "✓", "#ECFDF5", "#A7F3D0", "#10B981", "#065F46");

    public static NotificacionItem CrearAviso(string titulo, string detalle) => Crear(
        titulo, detalle, "aviso", "!", "#FFFBEB", "#FDE68A", "#F59E0B", "#92400E");

    public static NotificacionItem CrearError(string titulo, string detalle) => Crear(
        titulo, detalle, "error", "×", "#FEF2F2", "#FCA5A5", "#EF4444", "#991B1B");

    public static NotificacionItem DesdeHistorial(string titulo, string detalle, string tipo, DateTime fecha,
        string? destino = null, long? destinoId = null)
    {
        NotificacionItem item = tipo switch
        {
            "exito" => CrearExito(titulo, detalle),
            "error" => CrearError(titulo, detalle),
            _ => CrearAviso(titulo, detalle)
        };
        item.Fecha = fecha;
        item.Hora = fecha.ToString("dd/MM/yyyy HH:mm:ss");
        item.Destino = destino;
        item.DestinoId = destinoId;
        return item;
    }

    public NotificacionItem ConDestino(string destino, long id)
    {
        Destino = destino;
        DestinoId = id;
        return this;
    }

    private static NotificacionItem Crear(
        string titulo, string detalle, string tipo, string icono,
        string fondo, string borde, string acento, string texto) => new NotificacionItem
        {
            Titulo = titulo,
            Detalle = detalle,
            Tipo = tipo,
            Fecha = DateTime.Now,
            Hora = DateTime.Now.ToString("HH:mm:ss"),
            Icono = icono,
            Fondo = new SolidColorBrush(Color.Parse(fondo)),
            Borde = new SolidColorBrush(Color.Parse(borde)),
            Acento = new SolidColorBrush(Color.Parse(acento)),
            Texto = new SolidColorBrush(Color.Parse(texto))
        };
}
