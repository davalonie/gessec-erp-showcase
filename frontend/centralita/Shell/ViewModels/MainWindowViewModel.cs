using System;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Media;
using Avalonia.Threading;
using centralita.Core.Services;
using centralita.Shell.Services;
using centralita.Models;
using centralita.Modules.CentroOperativo.ViewModels;
using centralita.Modules.Activaciones.ViewModels;
using centralita.Modules.Llamadas.ViewModels;
using centralita.Modules.Incidencias.ViewModels;
using centralita.Modules.Patrullas.ViewModels;
using centralita.Modules.Vehiculos.ViewModels;
using centralita.Modules.Cuadrante.ViewModels;
using centralita.Modules.Urbanizaciones.ViewModels;
using centralita.Modules.Empleados.ViewModels;
using centralita.Modules.Residentes.ViewModels;
using centralita.Modules.Informes.ViewModels;
using centralita.Modules.Configuracion.ViewModels;
using centralita.Core.Auth;
using centralita.Modules.Autenticacion.Services;
using centralita.Services;
using centralita.ViewModels;

namespace centralita.Shell.ViewModels;

public class MainWindowViewModel : ViewModelBase, IDisposable
{
    private readonly EstadoSaludService _estadoSalud;
    private StompClient _stompClient;
    private string _webSocketUrlActual;
    private readonly DispatcherTimer _refrescoTimer = new();
    private bool _refrescoEnCurso;
    private bool _mostrarHistorialNotificaciones;
    private readonly Dictionary<Type, object> _vistas = new Dictionary<Type, object>();
    private readonly IViewModelFactory _viewModelFactory;
    private readonly Centralita.ApiClient.AlarmRealtimeClient _realtime;
    private readonly ISessionCoordinator _session;
    private readonly AuthApiService _auth;
    private readonly INavigationBus _navigation;
    private readonly IAlarmEventBus _alarmEvents;

    private static readonly IBrush Verde = new SolidColorBrush(Color.Parse("#10B981"));
    private static readonly IBrush Rojo = new SolidColorBrush(Color.Parse("#EF4444"));
    private static readonly IBrush Amarillo = new SolidColorBrush(Color.Parse("#F59E0B"));
    private static readonly IBrush Gris = new SolidColorBrush(Color.Parse("#94A3B8"));

    private const string WebSocketDestino = "/topic/alarmas";
    private const int MaxNotificaciones = 6;

    private object? _vistaActual;

    private string _tituloActual = "Centro operativo";
    private string _subtituloActual = "Control de llamadas, incidencias, alarmas y patrullas";
    private string _ultimaActualizacion = "Datos aún no actualizados";

    private string _textoSistemaConexion = "Comprobando sistema...";
    private string _textoApiRestConexion = "API REST comprobando...";
    private string _textoWebSocketConexion = "WebSocket comprobando...";

    private IBrush _colorSistemaConexion = Amarillo;
    private IBrush _colorApiRestConexion = Gris;
    private IBrush _colorWebSocketConexion = Gris;

    private bool _apiRestActiva;
    private bool _webSocketActivo;
    private string _textoBaseDatosConexion = "Base de datos comprobando...";
    private string _textoMensajeriaConexion = "Mensajería comprobando...";
    private string _textoReportsConexion = "Reports comprobando...";

    public MainWindowViewModel(IViewModelFactory viewModelFactory, Centralita.ApiClient.AlarmRealtimeClient realtime, ISessionCoordinator session, AuthApiService auth, EstadoSaludService estadoSalud, INavigationBus navigation, IAlarmEventBus alarmEvents)
    {
        _viewModelFactory = viewModelFactory;
        _realtime = realtime;
        _session = session;
        _auth = auth;
        _estadoSalud = estadoSalud;
        _navigation = navigation;
        _alarmEvents = alarmEvents;
        Notificaciones = new ObservableCollection<NotificacionItem>();
        HistorialNotificaciones = new ObservableCollection<NotificacionItem>(NotificationHistoryService.Cargar());
        NotificationService.NotificacionPublicada += OnNotificacionPublicada;

        ConfiguracionData configuracion = ConfiguracionApp.Cargar();
        _webSocketUrlActual = configuracion.WebSocketUrl;
        _stompClient = CrearStompClient(_webSocketUrlActual);
        _refrescoTimer.Tick += OnRefrescoTimer;
        ConfigurarRefresco();
        ConfiguracionApp.ConfiguracionCambiada += OnConfiguracionCambiada;

        CerrarNotificacionCommand = new RelayCommand<NotificacionItem>(CerrarNotificacion);
        MostrarHistorialCommand = new RelayCommand(() => MostrarHistorialNotificaciones = true);
        CerrarHistorialCommand = new RelayCommand(() => MostrarHistorialNotificaciones = false);
        LimpiarHistorialCommand = new RelayCommand(LimpiarHistorial);
        AbrirNotificacionCommand = new RelayCommand<NotificacionItem>(AbrirNotificacion);

        IrCentroOperativoCommand = new AsyncRelayCommand(IrCentroOperativoAsync);
        IrLlamadasCommand = new AsyncRelayCommand(IrLlamadasAsync);
        IrIncidenciasCommand = new AsyncRelayCommand(IrIncidenciasAsync);
        IrAlarmasCommand = new AsyncRelayCommand(IrAlarmasAsync);
        IrActivacionesCommand = new AsyncRelayCommand(IrActivacionesAsync);
        IrPatrullasCommand = new AsyncRelayCommand(IrPatrullasAsync);
        IrVehiculosCommand = new AsyncRelayCommand(IrVehiculosAsync);
        IrCuadranteCommand = new AsyncRelayCommand(IrCuadranteAsync);
        IrUrbanizacionesCommand = new AsyncRelayCommand(IrUrbanizacionesAsync);
        IrEmpleadosCommand = new AsyncRelayCommand(IrEmpleadosAsync);
        IrResidentesCommand = new AsyncRelayCommand(IrResidentesAsync);
        IrInformesCommand = new AsyncRelayCommand(IrInformesAsync);
        IrConfiguracionCommand = new AsyncRelayCommand(IrConfiguracionAsync);
        ComprobarEstadoSistemaCommand = new AsyncRelayCommand(ReintentarConexionAsync);
        CerrarSesionCommand = new RelayCommand(() => CerrarSesionSolicitada?.Invoke());

        _navigation.IncidenciaPorEventoSolicitada += OnIncidenciaPorEventoSolicitada;
        _navigation.IncidenciaSolicitada += OnIncidenciaSolicitada;
        _navigation.ActivacionSolicitada += OnActivacionSolicitada;
        _navigation.PatrullaSolicitada += OnPatrullaSolicitada;
        _navigation.LlamadaSolicitada += OnLlamadaSolicitada;

        VistaActual = _viewModelFactory.Create<CentroOperativoViewModel>();
        _vistas[typeof(CentroOperativoViewModel)] = VistaActual;
    }

    private void OnIncidenciaPorEventoSolicitada(long eventoId) =>
        _ = Observar(NavegarAIncidenciaPorEventoAsync(eventoId), "Navegación a incidencia por evento");

    private async Task NavegarAIncidenciaPorEventoAsync(long eventoId)
    {
        try
        {
            IncidenciasViewModel viewModel = ObtenerVista<IncidenciasViewModel>();
            await CambiarVistaAsync(
                viewModel,
                "Incidencias",
                "Seguimiento y resolución de incidencias");
            await viewModel.AbrirPorEventoAsync(eventoId);
        }
        catch (Exception ex)
        {
            AppLog.Error("Navegación a incidencia por evento", ex);
            NotificationService.Error("No se pudo abrir la incidencia", ex.Message);
        }
    }

    /// <summary>Se dispara al pulsar "Cerrar sesión"; lo gestiona la ventana.</summary>
    public event System.Action? CerrarSesionSolicitada;

    public ICommand IrCentroOperativoCommand { get; }

    public ICommand IrLlamadasCommand { get; }

    public ICommand IrIncidenciasCommand { get; }

    public ICommand IrAlarmasCommand { get; }

    public ICommand IrActivacionesCommand { get; }

    public ICommand IrPatrullasCommand { get; }

    public ICommand IrVehiculosCommand { get; }

    public ICommand IrCuadranteCommand { get; }

    public ICommand IrUrbanizacionesCommand { get; }

    public ICommand IrEmpleadosCommand { get; }
    public ICommand IrResidentesCommand { get; }

    public ICommand IrInformesCommand { get; }

    public ICommand IrConfiguracionCommand { get; }

    public ICommand ComprobarEstadoSistemaCommand { get; }

    public ICommand CerrarSesionCommand { get; }

    public ICommand CerrarNotificacionCommand { get; }
    public ICommand MostrarHistorialCommand { get; }
    public ICommand CerrarHistorialCommand { get; }
    public ICommand LimpiarHistorialCommand { get; }
    public ICommand AbrirNotificacionCommand { get; }

    public ObservableCollection<NotificacionItem> Notificaciones { get; }
    public ObservableCollection<NotificacionItem> HistorialNotificaciones { get; }
    public int TotalNotificacionesHistorial => HistorialNotificaciones.Count;
    public bool HayNotificacionesHistorial => HistorialNotificaciones.Count > 0;
    public bool MostrarHistorialNotificaciones
    {
        get => _mostrarHistorialNotificaciones;
        set => SetProperty(ref _mostrarHistorialNotificaciones, value);
    }

    private void LimpiarHistorial()
    {
        NotificationHistoryService.Limpiar();
        HistorialNotificaciones.Clear();
        OnPropertyChanged(nameof(TotalNotificacionesHistorial));
        OnPropertyChanged(nameof(HayNotificacionesHistorial));
    }

    private void AbrirNotificacion(NotificacionItem? notificacion) =>
        _ = Observar(AbrirNotificacionAsync(notificacion), "Navegación desde notificación");

    private async Task AbrirNotificacionAsync(NotificacionItem? notificacion)
    {
        if (notificacion?.DestinoId == null) return;
        MostrarHistorialNotificaciones = false;
        try
        {
            if (notificacion.Destino == "incidencia")
            {
                OnIncidenciaSolicitada(notificacion.DestinoId.Value);
                return;
            }
            if (notificacion.Destino == "empleado")
            {
                EmpleadosViewModel vm = ObtenerVista<EmpleadosViewModel>();
                await CambiarVistaAsync(vm, "Empleados", "Plantilla, ausencias y cuentas de acceso");
                await vm.AbrirPorIdAsync(notificacion.DestinoId.Value);
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("Navegación desde notificación", ex);
            NotificationService.Error("No se pudo abrir el elemento", ex.Message);
        }
    }

    public string UsuarioSesion => _session.UserName ?? "-";

    public string RolSesion => _session.Role.Nombre();
    public ISessionCoordinator Session => _session;
    public Task LogoutRemoteAsync()=>_auth.LogoutAsync();

    public object? VistaActual
    {
        get => _vistaActual;
        set
        {
            if (SetProperty(ref _vistaActual, value))
            {
                OnPropertyChanged(nameof(EsCentroOperativoActivo));
                OnPropertyChanged(nameof(EsLlamadasActivo));
                OnPropertyChanged(nameof(EsIncidenciasActivo));
                OnPropertyChanged(nameof(EsAlarmasActivo));
                OnPropertyChanged(nameof(EsActivacionesActivo));
                OnPropertyChanged(nameof(EsPatrullasActivo));
                OnPropertyChanged(nameof(EsVehiculosActivo));
                OnPropertyChanged(nameof(EsCuadranteActivo));
                OnPropertyChanged(nameof(EsUrbanizacionesActivo));
                OnPropertyChanged(nameof(EsEmpleadosActivo));
                OnPropertyChanged(nameof(EsResidentesActivo));
                OnPropertyChanged(nameof(EsInformesActivo));
                OnPropertyChanged(nameof(EsConfiguracionActivo));
            }
        }
    }

    public string TituloActual
    {
        get => _tituloActual;
        set => SetProperty(ref _tituloActual, value);
    }

    public string SubtituloActual
    {
        get => _subtituloActual;
        set => SetProperty(ref _subtituloActual, value);
    }

    public string TextoSistemaConexion
    {
        get => _textoSistemaConexion;
        set => SetProperty(ref _textoSistemaConexion, value);
    }

    public string TextoApiRestConexion
    {
        get => _textoApiRestConexion;
        set => SetProperty(ref _textoApiRestConexion, value);
    }

    public string TextoWebSocketConexion
    {
        get => _textoWebSocketConexion;
        set => SetProperty(ref _textoWebSocketConexion, value);
    }

    public IBrush ColorSistemaConexion
    {
        get => _colorSistemaConexion;
        set => SetProperty(ref _colorSistemaConexion, value);
    }

    public IBrush ColorApiRestConexion
    {
        get => _colorApiRestConexion;
        set => SetProperty(ref _colorApiRestConexion, value);
    }

    public IBrush ColorWebSocketConexion
    {
        get => _colorWebSocketConexion;
        set => SetProperty(ref _colorWebSocketConexion, value);
    }

    public bool ApiRestActiva
    {
        get => _apiRestActiva;
        set
        {
            if (SetProperty(ref _apiRestActiva, value))
            {
                OnPropertyChanged(nameof(MostrarBotonReintentar));
            }
        }
    }

    public bool WebSocketActivo
    {
        get => _webSocketActivo;
        set
        {
            if (SetProperty(ref _webSocketActivo, value))
            {
                OnPropertyChanged(nameof(MostrarBotonReintentar));
            }
        }
    }

    public bool EsCentroOperativoActivo
    {
        get => VistaActual is CentroOperativoViewModel;
    }

    public bool EsLlamadasActivo
    {
        get => VistaActual is LlamadasViewModel;
    }

    public bool EsIncidenciasActivo
    {
        get => VistaActual is IncidenciasViewModel;
    }

    public bool EsAlarmasActivo
    {
        get => VistaActual is AlarmasViewModel;
    }

    public bool EsActivacionesActivo
    {
        get => VistaActual is ActivacionesViewModel;
    }

    public bool EsPatrullasActivo
    {
        get => VistaActual is PatrullasViewModel;
    }

    public bool EsVehiculosActivo
    {
        get => VistaActual is VehiculosViewModel;
    }

    public bool EsCuadranteActivo
    {
        get => VistaActual is CuadranteViewModel;
    }

    public bool EsUrbanizacionesActivo
    {
        get => VistaActual is UrbanizacionesViewModel;
    }

    public bool EsEmpleadosActivo
    {
        get => VistaActual is EmpleadosViewModel;
    }

    public bool EsResidentesActivo
    {
        get => VistaActual is ResidentesViewModel;
    }

    public bool EsInformesActivo
    {
        get => VistaActual is InformesViewModel;
    }

    public bool EsConfiguracionActivo
    {
        get => VistaActual is ConfiguracionViewModel;
    }

    private async Task IrCentroOperativoAsync()
    {
        CentroOperativoViewModel viewModel = ObtenerVista<CentroOperativoViewModel>();

        await CambiarVistaAsync(
            viewModel,
            "Centro operativo",
            "Control de llamadas, incidencias, alarmas y patrullas");

        await viewModel.CargarAsync();
    }

    /// <summary>Carga los datos de la vista inicial (Centro operativo) al abrir la ventana.</summary>
    public async Task CargarVistaInicialAsync()
    {
        if (VistaActual is CentroOperativoViewModel centro)
        {
            await centro.CargarAsync();
        }
    }

    private async Task IrLlamadasAsync()
    {
        LlamadasViewModel viewModel = ObtenerVista<LlamadasViewModel>();

        await CambiarVistaAsync(
            viewModel,
            "Llamadas",
            "Atención telefónica y registro de llamadas");

        await viewModel.CargarAsync();
    }

    private async Task IrIncidenciasAsync()
    {
        IncidenciasViewModel viewModel = ObtenerVista<IncidenciasViewModel>();

        await CambiarVistaAsync(
            viewModel,
            "Incidencias",
            "Seguimiento y resolución de incidencias");

        await viewModel.CargarAsync();
    }

    private async Task IrAlarmasAsync()
    {
        AlarmasViewModel viewModel = ObtenerVista<AlarmasViewModel>();

        await CambiarVistaAsync(
            viewModel,
            "Alarmas",
            "Gestión de dispositivos, zonas y activaciones");

        await viewModel.CargarAlarmasAsync();
    }

    private async Task IrActivacionesAsync()
    {
        ActivacionesViewModel viewModel = ObtenerVista<ActivacionesViewModel>();

        await CambiarVistaAsync(
            viewModel,
            "Activaciones",
            "Activaciones de alarma en tiempo real y su gestión");

        await viewModel.CargarAsync();
    }

    private async Task IrPatrullasAsync()
    {
        PatrullasViewModel viewModel = ObtenerVista<PatrullasViewModel>();

        await CambiarVistaAsync(
            viewModel,
            "Patrullas",
            "Planificación y seguimiento de patrullas");

        await viewModel.CargarAsync();
    }

    private async Task IrVehiculosAsync()
    {
        VehiculosViewModel viewModel = ObtenerVista<VehiculosViewModel>();

        await CambiarVistaAsync(
            viewModel,
            "Vehículos",
            "Flota de vehículos de las patrullas");

        await viewModel.CargarAsync();
    }

    private async Task IrCuadranteAsync()
    {
        CuadranteViewModel viewModel = ObtenerVista<CuadranteViewModel>();

        await CambiarVistaAsync(
            viewModel,
            "Cuadrante de turnos",
            "Asignación de patrullas por día, urbanización y franja");

        await viewModel.CargarAsync();
    }

    private async Task IrUrbanizacionesAsync()
    {
        UrbanizacionesViewModel viewModel = ObtenerVista<UrbanizacionesViewModel>();

        await CambiarVistaAsync(
            viewModel,
            "Urbanizaciones",
            "Urbanizaciones, zonas, residencias y contratos");

        await viewModel.CargarAsync();
    }

    private async Task IrEmpleadosAsync()
    {
        EmpleadosViewModel viewModel = ObtenerVista<EmpleadosViewModel>();

        await CambiarVistaAsync(
            viewModel,
            "Empleados",
            "Plantilla, ausencias y cuentas de acceso");

        await viewModel.CargarEmpleadosAsync();
    }

    private async Task IrResidentesAsync()
    {
        ResidentesViewModel viewModel = ObtenerVista<ResidentesViewModel>();

        await CambiarVistaAsync(
            viewModel,
            "Residentes",
            "Vecinos registrados en las residencias");

        await viewModel.CargarAsync();
    }

    private async Task IrInformesAsync()
    {
        InformesViewModel viewModel = ObtenerVista<InformesViewModel>();

        await CambiarVistaAsync(
            viewModel,
            "Informes",
            "Generación de informes de gestión");

        await viewModel.CargarAsync();
    }

    private async Task IrConfiguracionAsync()
    {
        await CambiarVistaAsync(
            ObtenerVista<ConfiguracionViewModel>(),
            "Configuración",
            "Parámetros del sistema y preferencias");
    }

    private async Task CambiarVistaAsync(object nuevaVista, string titulo, string subtitulo)
    {
        // Cada módulo cancela sus propias cargas al abandonar la vista.
        if (VistaActual is INavigationViewModel navegableAnterior)
        {
            await navegableAnterior.OnNavigatedFromAsync();
        }

        VistaActual = nuevaVista;
        TituloActual = titulo;
        SubtituloActual = subtitulo;

        if (VistaActual is INavigationViewModel navegableNuevo)
        {
            await navegableNuevo.OnNavigatedToAsync();
        }
    }

    public string UltimaActualizacion
    {
        get => _ultimaActualizacion;
        private set => SetProperty(ref _ultimaActualizacion, value);
    }

    private void OnIncidenciaSolicitada(long incidenciaId) =>
        _ = Observar(NavegarAIncidenciaAsync(incidenciaId), "Navegación a incidencia");

    private async Task NavegarAIncidenciaAsync(long incidenciaId)
    {
        try
        {
            IncidenciasViewModel vm = ObtenerVista<IncidenciasViewModel>();
            await CambiarVistaAsync(vm, "Incidencias", "Seguimiento y resolución de incidencias");
            await vm.AbrirPorIdAsync(incidenciaId);
        }
        catch (Exception ex)
        {
            AppLog.Error("Navegación a incidencia", ex);
            NotificationService.Error("No se pudo abrir la incidencia", ex.Message);
        }
    }

    private void OnActivacionSolicitada(long activacionId) =>
        _ = Observar(NavegarAActivacionAsync(activacionId), "Navegación a activación");

    private async Task NavegarAActivacionAsync(long activacionId)
    {
        try
        {
            ActivacionesViewModel vm = ObtenerVista<ActivacionesViewModel>();
            await CambiarVistaAsync(vm, "Activaciones", "Activaciones de alarma en tiempo real y su gestión");
            await vm.AbrirPorIdAsync(activacionId);
        }
        catch (Exception ex)
        {
            AppLog.Error("Navegación a activación", ex);
            NotificationService.Error("No se pudo abrir la activación", ex.Message);
        }
    }

    private void OnPatrullaSolicitada(long patrullaId) =>
        _ = Observar(NavegarAPatrullaAsync(patrullaId), "Navegación a patrulla");

    private async Task NavegarAPatrullaAsync(long patrullaId)
    {
        try
        {
            PatrullasViewModel vm = ObtenerVista<PatrullasViewModel>();
            await CambiarVistaAsync(vm, "Patrullas", "Patrullas en servicio, turnos y asignaciones");
            await vm.AbrirPorIdAsync(patrullaId);
        }
        catch (Exception ex)
        {
            AppLog.Error("Navegación a patrulla", ex);
            NotificationService.Error("No se pudo abrir la patrulla", ex.Message);
        }
    }

    private void OnLlamadaSolicitada(long llamadaId) =>
        _ = Observar(NavegarALlamadaAsync(llamadaId), "Navegación a llamada");

    private async Task NavegarALlamadaAsync(long llamadaId)
    {
        try
        {
            LlamadasViewModel vm = ObtenerVista<LlamadasViewModel>();
            await CambiarVistaAsync(vm, "Llamadas", "Atención telefónica y registro de llamadas");
            await vm.AbrirPorIdAsync(llamadaId);
        }
        catch (Exception ex)
        {
            AppLog.Error("Navegación a llamada", ex);
            NotificationService.Error("No se pudo abrir la llamada", ex.Message);
        }
    }

    public string TextoBaseDatosConexion { get => _textoBaseDatosConexion; set => SetProperty(ref _textoBaseDatosConexion, value); }
    public string TextoMensajeriaConexion { get => _textoMensajeriaConexion; set => SetProperty(ref _textoMensajeriaConexion, value); }
    public string TextoReportsConexion { get => _textoReportsConexion; set => SetProperty(ref _textoReportsConexion, value); }

    private T ObtenerVista<T>() where T : class
    {
        if (_vistas.TryGetValue(typeof(T), out object? existente))
        {
            return (T)existente;
        }

        T vista = _viewModelFactory.Create<T>();
        _vistas[typeof(T)] = vista;
        return vista;
    }

    public void Dispose()
    {
        _refrescoTimer.Stop();
        _refrescoTimer.Tick -= OnRefrescoTimer;
        _navigation.IncidenciaPorEventoSolicitada -= OnIncidenciaPorEventoSolicitada;
        _navigation.IncidenciaSolicitada -= OnIncidenciaSolicitada;
        _navigation.ActivacionSolicitada -= OnActivacionSolicitada;
        _navigation.PatrullaSolicitada -= OnPatrullaSolicitada;
        _navigation.LlamadaSolicitada -= OnLlamadaSolicitada;
        ConfiguracionApp.ConfiguracionCambiada -= OnConfiguracionCambiada;
        NotificationService.NotificacionPublicada -= OnNotificacionPublicada;
        _stompClient.MensajeRecibido -= OnStompMensaje;
        _stompClient.ConexionCambiada -= OnStompConexion;
        _stompClient.EstadoCambiado -= OnStompEstado;
        _stompClient.Dispose();

        foreach (object vista in _vistas.Values)
        {
            if (vista is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }

        _vistas.Clear();
        GC.SuppressFinalize(this);
    }

    private StompClient CrearStompClient(string url)
    {
        StompClient cliente = new StompClient(_realtime);
        cliente.MensajeRecibido += OnStompMensaje;
        cliente.ConexionCambiada += OnStompConexion;
        cliente.EstadoCambiado += OnStompEstado;
        return cliente;
    }

    private void OnConfiguracionCambiada(ConfiguracionData configuracion)
    {
        Dispatcher.UIThread.Post(async () =>
        {
            ConfigurarRefresco();

            if (!string.Equals(_webSocketUrlActual, configuracion.WebSocketUrl, StringComparison.OrdinalIgnoreCase))
            {
                await _stompClient.DetenerAsync();
                _stompClient.MensajeRecibido -= OnStompMensaje;
                _stompClient.ConexionCambiada -= OnStompConexion;
                _stompClient.EstadoCambiado -= OnStompEstado;
                _webSocketUrlActual = configuracion.WebSocketUrl;
                _stompClient = CrearStompClient(_webSocketUrlActual);
                IniciarNotificaciones();
            }

            await ComprobarEstadoSistemaAsync();
        });
    }

    private void ConfigurarRefresco()
    {
        _refrescoTimer.Stop();
        _refrescoTimer.Interval = TimeSpan.FromSeconds(30);
        _refrescoTimer.Start();
    }

    private void OnRefrescoTimer(object? sender, EventArgs e) =>
        _ = Observar(RefrescarTimerAsync(), "Refresco automático");

    private async Task RefrescarTimerAsync()
    {
        if (_refrescoEnCurso || HayFormularioAbierto()) return;
        _refrescoEnCurso = true;
        try
        {
            await RefrescarVistaActualAsync();
        }
        catch (Exception ex)
        {
            AppLog.Error("Refresco automático", ex);
        }
        finally
        {
            _refrescoEnCurso = false;
        }
    }

    private bool HayFormularioAbierto() => VistaActual switch
    {
        AlarmasViewModel vm => vm.MostrarFormularioNuevaAlarma,
        PatrullasViewModel vm => vm.MostrarFormularioNuevaPatrulla,
        VehiculosViewModel vm => vm.MostrarFormulario,
        ResidentesViewModel vm => vm.MostrarFormulario,
        UrbanizacionesViewModel vm => vm.MostrarFormularioNuevaUrbanizacion
            || vm.MostrarFormularioContrato || vm.MostrarFormularioZona,
        _ => false
    };

    private static async Task Observar(Task tarea, string contexto)
    {
        try { await tarea; }
        catch (Exception ex) { AppLog.Error(contexto, ex); }
    }

    private async Task RefrescarVistaActualAsync()
    {
        Task carga = VistaActual switch
        {
            CentroOperativoViewModel vm => vm.CargarAsync(),
            LlamadasViewModel vm => vm.CargarAsync(),
            IncidenciasViewModel vm => vm.CargarAsync(),
            AlarmasViewModel vm => vm.CargarAlarmasAsync(),
            ActivacionesViewModel vm => vm.CargarAsync(),
            PatrullasViewModel vm => vm.CargarAsync(),
            VehiculosViewModel vm => vm.CargarAsync(),
            CuadranteViewModel vm => vm.CargarAsync(),
            UrbanizacionesViewModel vm => vm.CargarAsync(),
            EmpleadosViewModel vm => vm.CargarEmpleadosAsync(),
            ResidentesViewModel vm => vm.CargarAsync(),
            InformesViewModel vm => vm.CargarAsync(),
            _ => Task.CompletedTask
        };
        await carga;
        UltimaActualizacion = $"Actualizado a las {DateTime.Now:HH:mm:ss}";
    }

    private void OnStompEstado(string estado)
    {
        Dispatcher.UIThread.Post(() => TextoWebSocketConexion = estado);
    }

    private void OnNotificacionPublicada(NotificacionItem notificacion)
    {
        Dispatcher.UIThread.Post(async () =>
        {
            HistorialNotificaciones.Insert(0, notificacion);
            while (HistorialNotificaciones.Count > 100)
                HistorialNotificaciones.RemoveAt(HistorialNotificaciones.Count - 1);
            OnPropertyChanged(nameof(TotalNotificacionesHistorial));
            OnPropertyChanged(nameof(HayNotificacionesHistorial));

            Notificaciones.Insert(0, notificacion);
            while (Notificaciones.Count > MaxNotificaciones)
            {
                Notificaciones.RemoveAt(Notificaciones.Count - 1);
            }

            await Task.Delay(TimeSpan.FromSeconds(6));
            Notificaciones.Remove(notificacion);
        });
    }

    public async Task ComprobarEstadoSistemaAsync()
    {
        TextoSistemaConexion = "Comprobando sistema...";
        ColorSistemaConexion = Amarillo;

        TextoApiRestConexion = "API REST comprobando...";
        ColorApiRestConexion = Gris;

        EstadoSalud estado = await _estadoSalud.ComprobarAsync();
        ApiRestActiva = estado.Backend;
        TextoBaseDatosConexion = $"Base de datos: {EstadoSaludService.Mostrar(estado.BaseDatos)}";
        TextoMensajeriaConexion = $"Mensajería: {EstadoSaludService.Mostrar(estado.Mensajeria)}";
        TextoReportsConexion = $"Reports: {EstadoSaludService.Mostrar(estado.Reports)}";

        if (ApiRestActiva)
        {
            TextoApiRestConexion = "API REST activa";
            ColorApiRestConexion = Gris;
        }
        else
        {
            TextoApiRestConexion = "API REST sin conexión";
            ColorApiRestConexion = Rojo;
        }

        ActualizarEstadoCombinado();
        UltimaActualizacion = $"Estado comprobado a las {DateTime.Now:HH:mm:ss}";
    }

    private void ActualizarEstadoCombinado()
    {
        if (!ApiRestActiva)
        {
            TextoSistemaConexion = "Sistema desconectado";
            ColorSistemaConexion = Rojo;
        }
        else if (WebSocketActivo)
        {
            TextoSistemaConexion = "Sistema conectado";
            ColorSistemaConexion = Verde;
        }
        else
        {
            TextoSistemaConexion = "Sistema operativo · avisos desconectados";
            ColorSistemaConexion = Amarillo;
        }

        OnPropertyChanged(nameof(MostrarBotonReintentar));
    }

    private async Task ReintentarConexionAsync()
    {
        await ComprobarEstadoSistemaAsync();
        if (!ApiRestActiva)
        {
            return;
        }

        TextoWebSocketConexion = "WebSocket reconectando...";
        ColorWebSocketConexion = Amarillo;
        await _stompClient.DetenerAsync();
        _stompClient.Iniciar();
    }

    // ==========  NOTIFICACIONES EN TIEMPO REAL (WebSocket/STOMP)  ==========

    public void IniciarNotificaciones()
    {
        TextoWebSocketConexion = "WebSocket conectando...";
        ColorWebSocketConexion = Amarillo;

        _stompClient.Iniciar();
    }

    public async Task DetenerNotificacionesAsync()
    {
        await _stompClient.DetenerAsync();
    }

    private void OnStompConexion(bool conectado)
    {
        Dispatcher.UIThread.Post(() =>
        {
            WebSocketActivo = conectado;

            if (conectado)
            {
                TextoWebSocketConexion = "WebSocket activo";
                ColorWebSocketConexion = Gris;
            }
            else
            {
                TextoWebSocketConexion = "WebSocket sin conexión";
                ColorWebSocketConexion = Amarillo;
            }

            ActualizarEstadoCombinado();
        });
    }

    private void OnStompMensaje(string json)
    {
        Dispatcher.UIThread.Post(() =>
        {
            try
            {
                AlarmaActivaDto? dto =
                    JsonSerializer.Deserialize<AlarmaActivaDto>(json, Centralita.ApiClient.JsonDefaults.Options);

                Notificaciones.Insert(0, ConstruirNotificacion(dto));

                while (Notificaciones.Count > MaxNotificaciones)
                {
                    Notificaciones.RemoveAt(Notificaciones.Count - 1);
                }

                // Reparte la activación a las vistas suscritas (p. ej. Activaciones).
                if (dto != null)
                {
                    AlarmSoundService.ReproducirSiProcede();
                    _alarmEvents.Publicar(dto);
                }
            }
            catch
            {
                // payload inesperado: se ignora
            }
        });
    }

    private static NotificacionItem ConstruirNotificacion(AlarmaActivaDto? dto)
    {
        AlarmaDto? alarma = dto?.Alarma;

        string tipo = string.IsNullOrWhiteSpace(alarma?.TipoVisual) ? "Alarma" : alarma!.TipoVisual;

        string urbanizacion = alarma?.NombreUrbanizacion ?? string.Empty;
        string zona = alarma?.NombreZona ?? string.Empty;

        string ubicacion;
        if (!string.IsNullOrWhiteSpace(urbanizacion) && !string.IsNullOrWhiteSpace(zona))
        {
            ubicacion = $"{urbanizacion} · {zona}";
        }
        else if (!string.IsNullOrWhiteSpace(urbanizacion))
        {
            ubicacion = urbanizacion;
        }
        else if (!string.IsNullOrWhiteSpace(zona))
        {
            ubicacion = zona;
        }
        else
        {
            ubicacion = alarma != null ? $"Alarma #{alarma.Id}" : "Origen desconocido";
        }

        return new NotificacionItem
        {
            Titulo = $"Alarma activada: {tipo}",
            Subtitulo = ubicacion,
            Detalle = $"Estado: {dto?.EstadoActivacion ?? "NUEVA"}",
            Hora = FormatearHora(dto?.Momento)
        };
    }

    private static string FormatearHora(string? momentoIso)
    {
        if (!string.IsNullOrWhiteSpace(momentoIso) && DateTime.TryParse(momentoIso, out DateTime fecha))
        {
            return fecha.ToString("HH:mm:ss");
        }

        return DateTime.Now.ToString("HH:mm:ss");
    }

    private void CerrarNotificacion(NotificacionItem? item)
    {
        if (item != null)
        {
            Notificaciones.Remove(item);
        }
    }

    public bool MostrarBotonReintentar
    {
        get => !(ApiRestActiva && WebSocketActivo);
    }

}
