using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using centralita.Shell.ViewModels;

namespace centralita.Core.Services;

public static class NotificationHistoryService
{
    private const int Maximo = 100;
    private static readonly object Bloqueo = new();
    private static string Ruta => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "davalonie", "GESSEC", "notificaciones.json");
    private static readonly JsonSerializerOptions Opciones = new() { WriteIndented = true };

    public static List<NotificacionItem> Cargar()
    {
        lock (Bloqueo)
        {
            try
            {
                if (!File.Exists(Ruta)) return new List<NotificacionItem>();
                List<NotificacionGuardada> datos = JsonSerializer.Deserialize<List<NotificacionGuardada>>(
                    File.ReadAllText(Ruta), Opciones) ?? new();
                return datos.ConvertAll(d => NotificacionItem.DesdeHistorial(
                    d.Titulo, d.Detalle, d.Tipo, d.Fecha, d.Destino, d.DestinoId));
            }
            catch { return new List<NotificacionItem>(); }
        }
    }

    public static void Agregar(NotificacionItem item)
    {
        lock (Bloqueo)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Ruta)!);
                List<NotificacionGuardada> datos = File.Exists(Ruta)
                    ? JsonSerializer.Deserialize<List<NotificacionGuardada>>(File.ReadAllText(Ruta), Opciones) ?? new()
                    : new();
                datos.Insert(0, new NotificacionGuardada(item.Titulo, item.Detalle, item.Tipo, item.Fecha,
                    item.Destino, item.DestinoId));
                if (datos.Count > Maximo) datos.RemoveRange(Maximo, datos.Count - Maximo);
                File.WriteAllText(Ruta, JsonSerializer.Serialize(datos, Opciones));
            }
            catch { /* El historial no debe interrumpir la operación principal. */ }
        }
    }

    public static void Limpiar()
    {
        lock (Bloqueo)
        {
            try { if (File.Exists(Ruta)) File.Delete(Ruta); } catch { }
        }
    }

    private sealed record NotificacionGuardada(string Titulo, string Detalle, string Tipo, DateTime Fecha,
        string? Destino, long? DestinoId);
}
