using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace centralita.Core.Services;

/// <summary>Error devuelto por una operación contra la API remota.</summary>
public sealed class ApiException : Exception
{
    public ApiException(string message) : base(message)
    {
    }
}

/// <summary>Convierte respuestas de error HTTP en mensajes aptos para mostrar al usuario.</summary>
public static class ApiError
{
    public static async Task<string> ObtenerMensajeAsync(
        HttpResponseMessage respuesta,
        string? accion = null)
    {
        string? detalle = await LeerProblemDetailAsync(respuesta);
        string mensaje = !string.IsNullOrWhiteSpace(detalle)
            ? detalle
            : MensajePorEstado(respuesta.StatusCode);

        if (string.IsNullOrWhiteSpace(accion))
        {
            return mensaje;
        }

        return $"No se pudo {accion}. {mensaje}";
    }

    public static async Task GarantizarExitoAsync(
        HttpResponseMessage respuesta,
        string? accion = null)
    {
        if (!respuesta.IsSuccessStatusCode)
        {
            throw new ApiException(await ObtenerMensajeAsync(respuesta, accion));
        }
    }

    private static async Task<string?> LeerProblemDetailAsync(HttpResponseMessage respuesta)
    {
        try
        {
            string cuerpo = await respuesta.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(cuerpo))
            {
                return null;
            }

            using JsonDocument json = JsonDocument.Parse(cuerpo);
            JsonElement raiz = json.RootElement;

            if (raiz.ValueKind == JsonValueKind.Object)
            {
                if (ObtenerTexto(raiz, "detail") is { } detail)
                {
                    return detail;
                }

                if (ObtenerTexto(raiz, "message") is { } message)
                {
                    return message;
                }

                if (ObtenerTexto(raiz, "title") is { } title)
                {
                    return title;
                }
            }

            return null;
        }
        catch (JsonException)
        {
            // Nunca mostramos JSON o HTML sin procesar en la interfaz.
            return null;
        }
        catch
        {
            return null;
        }
    }

    private static string? ObtenerTexto(JsonElement raiz, string propiedad)
    {
        if (!raiz.TryGetProperty(propiedad, out JsonElement valor) ||
            valor.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        string? texto = valor.GetString()?.Trim();
        return string.IsNullOrWhiteSpace(texto) ? null : texto;
    }

    private static string MensajePorEstado(HttpStatusCode estado) => estado switch
    {
        HttpStatusCode.BadRequest => "Revisa los datos introducidos.",
        HttpStatusCode.Unauthorized => "Tu sesión no es válida o ha caducado.",
        HttpStatusCode.Forbidden => "No tienes permisos para realizar esta operación.",
        HttpStatusCode.NotFound => "No se encontró el recurso solicitado.",
        HttpStatusCode.Conflict => "La operación entra en conflicto con datos existentes.",
        HttpStatusCode.UnprocessableEntity => "Los datos introducidos no son válidos.",
        HttpStatusCode.TooManyRequests => "Se han realizado demasiadas solicitudes. Espera unos segundos.",
        >= HttpStatusCode.InternalServerError => "El servidor no pudo completar la operación.",
        _ => $"El servidor rechazó la operación (código {(int)estado})."
    };
}
