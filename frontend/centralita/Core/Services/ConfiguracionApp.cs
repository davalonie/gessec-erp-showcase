using System;
using System.IO;
using System.Text.Json;

namespace centralita.Core.Services;

/// <summary>Ajustes de la aplicación, persistidos en JSON en el directorio de configuración del usuario.</summary>
public sealed class ConfiguracionData
{
    // false = primer arranque: se pedirá la cadena de conexión antes del login.
    public bool Configurado { get; set; }

    public string ApiUrl { get; set; } = ConfiguracionApp.DefaultApiUrl;
    public string WebSocketUrl { get; set; } = "ws://localhost:8080/ws/websocket";
    public string Tema { get; set; } = "Claro";
    public string ElementosPorPagina { get; set; } = "20";
    public string DiasAvisoHabilitacion { get; set; } = "30";
    public string TiempoRespuestaObjetivo { get; set; } = "15";
    public bool AvisosSonoros { get; set; } = true;
    public string MinutosBloqueoInactividad { get; set; } = "15";
    public string ZonaHoraria { get; set; } = TimeZoneInfo.Local.Id;

    // Estado de la ventana principal (tamaño y posición). Null = sin guardar todavía.
    public double? VentanaAncho { get; set; }
    public double? VentanaAlto { get; set; }
    public int? VentanaX { get; set; }
    public int? VentanaY { get; set; }
    public bool VentanaMaximizada { get; set; }

    // Último usuario que inició sesión (antes en centralita.json). Nunca la contraseña.
    public string UltimoUsuario { get; set; } = string.Empty;

    // Posición de la ventana de acceso (login). Null = centrada.
    public int? LoginX { get; set; }
    public int? LoginY { get; set; }
}

public static class ConfiguracionApp
{
    public const string DefaultApiUrl = "http://localhost:8080/api/v1/";
    public static event Action<ConfiguracionData>? ConfiguracionCambiada;

    private static string Directorio =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "davalonie",
            "GESSEC");

    private static string Ruta => Path.Combine(Directorio, "configuracion.json");

    private static readonly JsonSerializerOptions Opciones = new JsonSerializerOptions
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public static ConfiguracionData Cargar()
    {
        try
        {
            if (!File.Exists(Ruta))
            {
                // Primer arranque: creamos el fichero con valores por defecto.
                ConfiguracionData porDefecto = new ConfiguracionData();
                Guardar(porDefecto);
                return porDefecto;
            }

            string json = File.ReadAllText(Ruta);
            return JsonSerializer.Deserialize<ConfiguracionData>(json, Opciones) ?? new ConfiguracionData();
        }
        catch
        {
            return new ConfiguracionData();
        }
    }

    public static void Guardar(ConfiguracionData datos)
    {
        try
        {
            Directory.CreateDirectory(Directorio);
            File.WriteAllText(Ruta, JsonSerializer.Serialize(datos, Opciones));
        }
        catch
        {
            // preferencias no críticas
        }
    }

    public static void NotificarCambioConexion(ConfiguracionData datos) =>
        ConfiguracionCambiada?.Invoke(datos);

    public static string DerivarWebSocketUrl(string apiUrl)
    {
        if (!Uri.TryCreate(apiUrl.Trim(), UriKind.Absolute, out Uri? uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return "ws://localhost:8080/ws/websocket";
        }

        string esquema = uri.Scheme == Uri.UriSchemeHttps ? "wss" : "ws";
        return $"{esquema}://{uri.Authority}/ws/websocket";
    }
}
