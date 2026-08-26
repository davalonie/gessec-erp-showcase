using System;
using centralita.Shell.ViewModels;

namespace centralita.Core.Services;

/// <summary>Canal único de avisos flotantes para todos los módulos.</summary>
public static class NotificationService
{
    public static event Action<NotificacionItem>? NotificacionPublicada;

    public static void Exito(string titulo, string detalle) =>
        Publicar(NotificacionItem.CrearExito(titulo, detalle));

    public static void Aviso(string titulo, string detalle) =>
        Publicar(NotificacionItem.CrearAviso(titulo, detalle));

    public static void Aviso(string titulo, string detalle, string destino, long destinoId) =>
        Publicar(NotificacionItem.CrearAviso(titulo, detalle).ConDestino(destino, destinoId));

    public static void Error(string titulo, string detalle) =>
        Publicar(NotificacionItem.CrearError(titulo, detalle));

    public static void Publicar(NotificacionItem notificacion)
    {
        NotificationHistoryService.Agregar(notificacion);
        NotificacionPublicada?.Invoke(notificacion);
    }
}
