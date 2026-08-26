using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Reflection;
using System.Threading.Tasks;
using centralita.Core.Services;
using centralita.ViewModels;

namespace centralita.Modules.Configuracion.ViewModels;

public class ConfiguracionViewModel : ViewModelBase
{
    private string _apiUrl = ConfiguracionApp.DefaultApiUrl;
    private string _webSocketUrl = "ws://localhost:8080/ws/websocket";

    private string _temaSeleccionado = "Claro";

    private string _elementosPorPagina = "20";
    private string _minutosBloqueoInactividad = "15";

    private string _diasAvisoHabilitacion = "30";
    private string _tiempoRespuestaObjetivo = "15";

    private bool _avisosSonoros = true;

    private bool _mensajeGuardadoVisible;
    private string _mensajeGuardado = string.Empty;

    public ConfiguracionViewModel()
    {
        Temas = new ObservableCollection<string> { "Claro", "Oscuro" };

        GuardarCommand = new RelayCommand(Guardar);
        RestablecerCommand = new RelayCommand(Restablecer);
        ExportarRegistrosCommand = new AsyncRelayCommand(ExportarRegistrosAsync);

        CargarDesdeFichero();
    }

    private void CargarDesdeFichero()
    {
        ConfiguracionData d = ConfiguracionApp.Cargar();
        _apiUrl = d.ApiUrl;
        _webSocketUrl = d.WebSocketUrl;
        _temaSeleccionado = d.Tema == "Oscuro" ? "Oscuro" : "Claro";
        _elementosPorPagina = d.ElementosPorPagina;
        _minutosBloqueoInactividad = d.MinutosBloqueoInactividad;
        _diasAvisoHabilitacion = d.DiasAvisoHabilitacion;
        _tiempoRespuestaObjetivo = d.TiempoRespuestaObjetivo;
        _avisosSonoros = d.AvisosSonoros;
    }

    public ObservableCollection<string> Temas { get; }

    public ICommand GuardarCommand { get; }

    public ICommand RestablecerCommand { get; }

    public ICommand ExportarRegistrosCommand { get; }

    public string ApiUrl
    {
        get => _apiUrl;
        set => SetProperty(ref _apiUrl, value);
    }

    public string WebSocketUrl
    {
        get => _webSocketUrl;
        set => SetProperty(ref _webSocketUrl, value);
    }

    public string TemaSeleccionado
    {
        get => _temaSeleccionado;
        set => SetProperty(ref _temaSeleccionado, value);
    }

    public string ElementosPorPagina
    {
        get => _elementosPorPagina;
        set => SetProperty(ref _elementosPorPagina, value);
    }

    public string MinutosBloqueoInactividad
    {
        get => _minutosBloqueoInactividad;
        set => SetProperty(ref _minutosBloqueoInactividad, value);
    }

    public string DiasAvisoHabilitacion
    {
        get => _diasAvisoHabilitacion;
        set => SetProperty(ref _diasAvisoHabilitacion, value);
    }

    public string TiempoRespuestaObjetivo
    {
        get => _tiempoRespuestaObjetivo;
        set => SetProperty(ref _tiempoRespuestaObjetivo, value);
    }

    public bool AvisosSonoros
    {
        get => _avisosSonoros;
        set => SetProperty(ref _avisosSonoros, value);
    }

    public bool MensajeGuardadoVisible
    {
        get => _mensajeGuardadoVisible;
        set => SetProperty(ref _mensajeGuardadoVisible, value);
    }

    public string MensajeGuardado
    {
        get => _mensajeGuardado;
        set => SetProperty(ref _mensajeGuardado, value);
    }

    public string Version => $"Gessec Centralita · versión {ObtenerVersionAplicacion()}{SufijoDesarrollo}";

    private static string ObtenerVersionAplicacion()
    {
        Assembly ensamblado = typeof(ConfiguracionViewModel).Assembly;
        string? versionInformativa = ensamblado
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        if (!string.IsNullOrWhiteSpace(versionInformativa))
        {
            // El SDK puede añadir el commit como metadata: 1.2.3+abc123.
            // Es útil para diagnóstico interno, pero no forma parte de la versión visible.
            return versionInformativa.Split('+', 2)[0];
        }

        return ensamblado.GetName().Version?.ToString(3) ?? "desconocida";
    }

#if DEBUG
    private const string SufijoDesarrollo = " (desarrollo)";
#else
    private const string SufijoDesarrollo = "";
#endif

    private void Guardar()
    {
        if (!Uri.TryCreate(ApiUrl?.Trim(), UriKind.Absolute, out Uri? apiUri) ||
            (apiUri.Scheme != Uri.UriSchemeHttp && apiUri.Scheme != Uri.UriSchemeHttps))
        {
            MensajeGuardado = "La URL de la API debe comenzar por http:// o https://.";
            MensajeGuardadoVisible = true;
            return;
        }

        if (string.IsNullOrWhiteSpace(WebSocketUrl))
        {
            WebSocketUrl = ConfiguracionApp.DerivarWebSocketUrl(ApiUrl);
        }

        if (!Uri.TryCreate(WebSocketUrl.Trim(), UriKind.Absolute, out Uri? wsUri) ||
            (wsUri.Scheme != "ws" && wsUri.Scheme != "wss"))
        {
            MensajeGuardado = "La URL del WebSocket debe comenzar por ws:// o wss://.";
            MensajeGuardadoVisible = true;
            return;
        }

        if (!int.TryParse(ElementosPorPagina, out int elementos) || elementos is < 5 or > 200)
        {
            MostrarError("Los elementos por página deben estar entre 5 y 200.");
            return;
        }

        if (!int.TryParse(MinutosBloqueoInactividad, out int minutosBloqueo) || minutosBloqueo is < 1 or > 480)
        {
            MostrarError("El bloqueo por inactividad debe estar entre 1 y 480 minutos.");
            return;
        }

        if (!int.TryParse(DiasAvisoHabilitacion, out int diasAviso) || diasAviso is < 1 or > 365)
        {
            MostrarError("El aviso de habilitaciones debe estar entre 1 y 365 días.");
            return;
        }

        if (!int.TryParse(TiempoRespuestaObjetivo, out int tiempoObjetivo) || tiempoObjetivo is < 1 or > 1440)
        {
            MostrarError("El tiempo de respuesta objetivo debe estar entre 1 y 1.440 minutos.");
            return;
        }

        // Cargamos el fichero actual para preservar el estado de la ventana
        // (tamaño/posición), que se guarda desde MainWindow.
        ConfiguracionData datos = ConfiguracionApp.Cargar();

        datos.ApiUrl = ApiUrl;
        datos.WebSocketUrl = WebSocketUrl;
        datos.Tema = TemaSeleccionado;
        datos.ElementosPorPagina = ElementosPorPagina;
        datos.MinutosBloqueoInactividad = MinutosBloqueoInactividad;
        datos.DiasAvisoHabilitacion = diasAviso.ToString();
        datos.TiempoRespuestaObjetivo = tiempoObjetivo.ToString();
        datos.AvisosSonoros = AvisosSonoros;

        ConfiguracionApp.Guardar(datos);

        AppearanceService.Aplicar(datos);
        ConfiguracionApp.NotificarCambioConexion(datos);

        // Refresca el tamaño de página para que los siguientes listados lo usen.
        Paginacion.Refrescar();

        MensajeGuardado = "Configuración guardada. Las conexiones se han actualizado.";
        MensajeGuardadoVisible = true;
    }

    private void Restablecer()
    {
        ApiUrl = ConfiguracionApp.DefaultApiUrl;
        WebSocketUrl = "ws://localhost:8080/ws/websocket";
        TemaSeleccionado = "Claro";
        ElementosPorPagina = "20";
        MinutosBloqueoInactividad = "15";
        DiasAvisoHabilitacion = "30";
        TiempoRespuestaObjetivo = "15";
        AvisosSonoros = true;
        MensajeGuardadoVisible = false;
        MensajeGuardado = string.Empty;
    }

    private async Task ExportarRegistrosAsync()
    {
        try
        {
            string ruta = await AppLog.ExportarAsync();
            MensajeGuardado = $"Registros exportados en {ruta}";
            MensajeGuardadoVisible = true;
            NotificationService.Exito("Registros exportados", ruta);
        }
        catch (Exception ex)
        {
            AppLog.Error("Exportación de registros", ex);
            MostrarError($"No se pudieron exportar los registros: {ex.Message}");
        }
    }

    private void MostrarError(string mensaje)
    {
        MensajeGuardado = mensaje;
        MensajeGuardadoVisible = true;
    }
}
