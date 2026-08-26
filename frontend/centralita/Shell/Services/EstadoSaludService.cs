using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using centralita.Core.Services;

namespace centralita.Shell.Services;

public readonly record struct EstadoSalud(bool Backend, bool? BaseDatos, bool? Mensajeria, bool? Reports);

/// <summary>Coordina el sondeo de infraestructura fuera del ViewModel de navegación.</summary>
public sealed class EstadoSaludService(HttpClient httpClient, Centralita.ApiClient.IBackendEndpointProvider endpoint)
{
    public async Task<EstadoSalud> ComprobarAsync()
    {
        try
        {
            using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(3));
            // Readiness expresa si la API puede atender tráfico. El estado agregado
            // también incluye integraciones auxiliares y puede estar DOWN aunque
            // REST, autenticación y la base de datos sigan operativos.
            Uri healthUri = new(endpoint.BaseUri, "/actuator/health/readiness");
            using HttpResponseMessage response = await httpClient.GetAsync(healthUri, timeout.Token);
            using JsonDocument document = JsonDocument.Parse(
                await response.Content.ReadAsStringAsync(timeout.Token));
            JsonElement components = document.RootElement.TryGetProperty("components", out JsonElement value)
                ? value : default;
            return new EstadoSalud(response.IsSuccessStatusCode, EstaArriba(components, "db"),
                EstaArriba(components, "rabbit"), EstaArriba(components, "reports"));
        }
        catch
        {
            return new EstadoSalud(false, null, null, null);
        }
    }

    public static string Mostrar(bool? estado) => estado switch
    {
        true => "activa",
        false => "sin conexión",
        null => "no disponible"
    };

    private static bool? EstaArriba(JsonElement components, string name) =>
        components.ValueKind == JsonValueKind.Object &&
        components.TryGetProperty(name, out JsonElement component) &&
        component.TryGetProperty("status", out JsonElement status)
            ? string.Equals(status.GetString(), "UP", StringComparison.OrdinalIgnoreCase)
            : null;
}
