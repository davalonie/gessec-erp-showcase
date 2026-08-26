using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Media;
using centralita.Core.Services;
using centralita.Core.ViewModels;
using centralita.Models;
using centralita.Modules.Activaciones.Services;
using centralita.Modules.Incidencias.Services;
using centralita.ViewModels;

namespace centralita.Modules.Activaciones.ViewModels;

public class ActivacionesViewModel : ListadoPaginadoViewModel<ActivacionItem>
{
    private static readonly IBrush ColorCorrecto = new SolidColorBrush(Color.Parse("#10B981"));
    private static readonly IBrush ColorAviso = new SolidColorBrush(Color.Parse("#F59E0B"));
    private static readonly IBrush ColorError = new SolidColorBrush(Color.Parse("#EF4444"));
    private static readonly IBrush ColorInfo = new SolidColorBrush(Color.Parse("#2563EB"));

    private readonly ActivacionesApiService _api;
    private readonly IncidenciasApiService _incidenciasApi;
    private readonly Dictionary<long, long> _incidenciaPorEvento = new Dictionary<long, long>();

    private ActivacionItem? _seleccionada;
    private string _estadoFiltro = "Todos";
    private string _urbanizacionFiltro = "Todas";
    private string _textoBusqueda = string.Empty;
    private bool _actualizandoCombo;

    // Totales globales (toda la BD) para las tarjetas.
    private int _statTotal;
    private int _statRecibidas;
    private int _statEnProceso;
    private int _statTerminadas;

    private string _mensajeUsuario = string.Empty;
    private bool _mensajeUsuarioVisible;
    private IBrush _colorMensajeUsuario = ColorInfo;

    private bool _mostrarFormIncidencia;
    private string _descripcionIncidencia = string.Empty;
    private string _mensajeIncidencia = string.Empty;
    private bool _mensajeIncidenciaVisible;

    private readonly INavigationBus _navigation;
    private readonly IAlarmEventBus _alarmEvents;
    public ActivacionesViewModel(ActivacionesApiService api, IncidenciasApiService incidenciasApi, INavigationBus navigation, IAlarmEventBus alarmEvents)
    {
        _api = api;
        _incidenciasApi = incidenciasApi;
        _navigation = navigation;
        _alarmEvents = alarmEvents;
        Activaciones = new ObservableCollection<ActivacionItem>();
        ActivacionesFiltradas = new ObservableCollection<ActivacionItem>();

        EstadosFiltro = new ObservableCollection<string>
        {
            "Todos", "Recibida", "Verificando", "Confirmada", "En curso", "Falsa", "Resuelta"
        };
        UrbanizacionesFiltro = new ObservableCollection<string> { "Todas" };

        LimpiarFiltrosCommand = new RelayCommand(LimpiarFiltros);

        VerificarCommand = new AsyncRelayCommand(() => CambiarEstadoAsync("VERIFICANDO"), PuedeGestionar);
        ConfirmarCommand = new AsyncRelayCommand(() => CambiarEstadoAsync("CONFIRMADA"), PuedeGestionar);
        EnCursoCommand = new AsyncRelayCommand(() => CambiarEstadoAsync("EN_CURSO"), PuedeGestionar);
        MarcarFalsaCommand = new AsyncRelayCommand(() => CambiarEstadoAsync("FALSA"), PuedeGestionar);
        ResolverCommand = new AsyncRelayCommand(() => CambiarEstadoAsync("RESUELTA"), PuedeGestionar);

        AbrirCrearIncidenciaCommand = new RelayCommand(AbrirCrearIncidencia, () => Seleccionada != null);
        AccionIncidenciaCommand = new RelayCommand(EjecutarAccionIncidencia, () => Seleccionada != null);
        CancelarCrearIncidenciaCommand = new RelayCommand(() => MostrarFormIncidencia = false);
        GuardarIncidenciaCommand = new AsyncRelayCommand(GuardarIncidenciaAsync);

        _alarmEvents.ActivacionRecibida += OnActivacionRecibida;
    }

    public ObservableCollection<ActivacionItem> Activaciones { get; }
    public ObservableCollection<ActivacionItem> ActivacionesFiltradas { get; }
    public ObservableCollection<string> EstadosFiltro { get; }
    public ObservableCollection<string> UrbanizacionesFiltro { get; }

    public ICommand LimpiarFiltrosCommand { get; }
    public ICommand VerificarCommand { get; }
    public ICommand ConfirmarCommand { get; }
    public ICommand EnCursoCommand { get; }
    public ICommand MarcarFalsaCommand { get; }
    public ICommand ResolverCommand { get; }
    public ICommand AbrirCrearIncidenciaCommand { get; }
    public ICommand AccionIncidenciaCommand { get; }
    public ICommand CancelarCrearIncidenciaCommand { get; }
    public ICommand GuardarIncidenciaCommand { get; }

    public bool TieneIncidenciaAsociada => Seleccionada?.IncidenciaAsociadaId != null;

    public string TextoBotonIncidencia =>
        TieneIncidenciaAsociada ? "Consultar incidencia asociada" : "Crear incidencia";

    public bool MostrarGestionEstado => Seleccionada != null && !Seleccionada.EsTerminal;

    public bool MostrarFormIncidencia
    {
        get => _mostrarFormIncidencia;
        set => SetProperty(ref _mostrarFormIncidencia, value);
    }

    public string DescripcionIncidencia
    {
        get => _descripcionIncidencia;
        set => SetProperty(ref _descripcionIncidencia, value);
    }

    public string MensajeIncidencia
    {
        get => _mensajeIncidencia;
        set { if (SetProperty(ref _mensajeIncidencia, value)) MensajeIncidenciaVisible = !string.IsNullOrWhiteSpace(value); }
    }

    public bool MensajeIncidenciaVisible
    {
        get => _mensajeIncidenciaVisible;
        set => SetProperty(ref _mensajeIncidenciaVisible, value);
    }

    public string IncidenciaEncabezado =>
        Seleccionada != null ? $"Activación #{Seleccionada.Id} · {Seleccionada.Tipo}" : "Sin activación";

    public ActivacionItem? Seleccionada
    {
        get => _seleccionada;
        set
        {
            if (SetProperty(ref _seleccionada, value))
            {
                OnPropertyChanged(nameof(HaySeleccion));
                OnPropertyChanged(nameof(MostrarGestionEstado));
                RefrescarAcciones();
            }
        }
    }

    public bool HaySeleccion => Seleccionada != null;

    public string EstadoFiltro
    {
        get => _estadoFiltro;
        set { if (SetProperty(ref _estadoFiltro, value)) AplicarFiltros(); }
    }

    public string UrbanizacionFiltro
    {
        get => _urbanizacionFiltro;
        set { if (SetProperty(ref _urbanizacionFiltro, value) && !_actualizandoCombo) AplicarFiltros(); }
    }

    public string TextoBusqueda
    {
        get => _textoBusqueda;
        set { if (SetProperty(ref _textoBusqueda, value)) DispararBusquedaConRetardo(); }
    }

    protected override Task RecargarAsync() => CargarAsync();

    public async Task AbrirPorIdAsync(long activacionId)
    {
        // Mismo comportamiento que al abrir una llamada de origen: reflejar el ID en los
        // filtros visibles y cargar desde la primera página. Después restringimos por ID
        // exacto para que una búsqueda de 3197 no muestre 31970 u otras coincidencias.
        _estadoFiltro = "Todos";
        OnPropertyChanged(nameof(EstadoFiltro));
        _urbanizacionFiltro = "Todas";
        OnPropertyChanged(nameof(UrbanizacionFiltro));
        _textoBusqueda = activacionId.ToString();
        OnPropertyChanged(nameof(TextoBusqueda));
        _paginaActual = 0;

        Task<AlarmaActivaDto?> activacionTask = _api.GetPorIdAsync(activacionId);
        Task<IncidenciaDto?> incidenciaTask = _incidenciasApi.GetPorEventoAsync(activacionId);
        await Task.WhenAll(activacionTask, incidenciaTask);

        AlarmaActivaDto? dto = await activacionTask;
        if (dto == null) return;

        _incidenciaPorEvento.Clear();
        IncidenciaDto? incidencia = await incidenciaTask;
        if (incidencia != null) _incidenciaPorEvento[activacionId] = incidencia.Id;

        ActivacionItem item = new(dto);
        item.IncidenciaAsociadaId = _incidenciaPorEvento.TryGetValue(item.Id, out long incidenciaId)
            ? incidenciaId
            : (long?)null;
        Activaciones.Clear();
        Activaciones.Add(item);
        ActivacionesFiltradas.Clear();
        ActivacionesFiltradas.Add(item);
        _totalElementos = 1;
        _totalPaginas = 1;
        Seleccionada = item;
        RefrescarTotales();
    }

    public string MensajeUsuario
    {
        get => _mensajeUsuario;
        set => SetProperty(ref _mensajeUsuario, value);
    }

    public bool MensajeUsuarioVisible
    {
        get => _mensajeUsuarioVisible;
        set => SetProperty(ref _mensajeUsuarioVisible, value);
    }

    public IBrush ColorMensajeUsuario
    {
        get => _colorMensajeUsuario;
        set => SetProperty(ref _colorMensajeUsuario, value);
    }

    public int TotalActivaciones => _statTotal;

    public int TotalRecibidas => _statRecibidas;

    public int TotalEnProceso => _statEnProceso;

    public int TotalTerminadas => _statTerminadas;

    public string TextoMostrando =>
        _totalPaginas > 1
            ? $"Página {_paginaActual + 1} de {_totalPaginas} · {_totalElementos} activaciones"
            : $"{ActivacionesFiltradas.Count} activaciones";

    private int Contar(string estado)
    {
        int total = 0;
        foreach (ActivacionItem a in Activaciones)
        {
            if (a.Estado == estado)
            {
                total++;
            }
        }
        return total;
    }

    public async Task CargarAsync()
    {
        long? seleccionAnterior = Seleccionada?.Id;
        try
        {
            EstaCargando = true;

            string? busqueda = string.IsNullOrWhiteSpace(TextoBusqueda) ? null : TextoBusqueda.Trim();
            string? estado = EstadoFiltro == "Todos" ? null : EstadoFiltro;
            string? urb = UrbanizacionFiltro == "Todas" ? null : UrbanizacionFiltro;

            // Filtros, orden (id desc) y paginación en servidor; estadísticas embebidas.
            ActivacionListadoRespuesta r =
                await _api.GetListadoAsync(_paginaActual, TamanoPagina, busqueda, estado, urb);

            if (r.Content.Count == 0 && _paginaActual > 0) { _paginaActual--; await CargarAsync(); return; }

            _totalPaginas = r.TotalPages;
            _totalElementos = r.TotalElements;
            _statTotal = (int)r.Estadisticas.Total;
            _statRecibidas = (int)r.Estadisticas.Recibidas;
            _statEnProceso = (int)r.Estadisticas.EnProceso;
            _statTerminadas = (int)r.Estadisticas.Terminadas;

            Activaciones.Clear();
            foreach (AlarmaActivaDto dto in r.Content)
            {
                ActivacionItem item = new(dto)
                {
                    IncidenciaAsociadaId = dto.IncidenciaAsociadaId
                };
                Activaciones.Add(item);
            }

            ActivacionesFiltradas.Clear();
            foreach (ActivacionItem a in Activaciones)
            {
                ActivacionesFiltradas.Add(a);
            }

            ActualizarUrbanizacionesFiltro(r.OpcionesFiltro);

            ActivacionItem? preservada = null;
            foreach (ActivacionItem item in ActivacionesFiltradas) if (item.Id == seleccionAnterior) { preservada = item; break; }
            Seleccionada = preservada ?? (ActivacionesFiltradas.Count > 0 ? ActivacionesFiltradas[0] : null);
            RefrescarTotales();
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            Activaciones.Clear();
            ActivacionesFiltradas.Clear();
            _totalPaginas = 0;
            _totalElementos = 0;
            _statTotal = _statRecibidas = _statEnProceso = _statTerminadas = 0;
            RefrescarTotales();
            await MostrarMensajeAsync(MensajeCarga(ex), ColorError);
        }
        finally
        {
            EstaCargando = false;
        }
    }

    private static string MensajeCarga(Exception ex)
    {
        if (ex is System.Net.Http.HttpRequestException httpEx)
        {
            if (httpEx.StatusCode == System.Net.HttpStatusCode.Forbidden)
            {
                return "No tienes permisos para ver las activaciones (requiere OPERADOR o ADMIN).";
            }
            if (httpEx.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                return "Tu sesión no es válida o ha caducado. Vuelve a iniciar sesión.";
            }
        }

        return "No se pudieron cargar las activaciones. ¿Está el backend en marcha?";
    }

    private void OnActivacionRecibida(AlarmaActivaDto dto)
    {
        // El bus se publica en el hilo de UI, así que es seguro tocar las colecciones.
        ActivacionItem? existente = null;
        foreach (ActivacionItem a in Activaciones)
        {
            if (a.Id == dto.Id)
            {
                existente = a;
                break;
            }
        }

        bool sinFiltros = EstadoFiltro == "Todos" && UrbanizacionFiltro == "Todas"
                          && string.IsNullOrWhiteSpace(TextoBusqueda);

        if (existente != null)
        {
            existente.Estado = dto.EstadoActivacion ?? existente.Estado;
        }
        else if (_paginaActual == 0 && sinFiltros)
        {
            // Solo prepende en la 1ª página y sin filtros (para no romper la paginación filtrada).
            ActivacionItem nueva = new ActivacionItem(dto);
            Activaciones.Insert(0, nueva);
            ActivacionesFiltradas.Insert(0, nueva);
            _totalElementos++;
            _statTotal++;
            _statRecibidas++;
        }
        else
        {
            // En otras páginas / con filtros no alteramos la lista; se verá al refrescar.
            return;
        }

        RefrescarTotales();

        _ = MostrarMensajeAsync("Nueva activación de alarma recibida en tiempo real.", ColorAviso);
    }

    private async Task CambiarEstadoAsync(string estadoDestino)
    {
        if (Seleccionada == null)
        {
            return;
        }

        long id = Seleccionada.Id;

        try
        {
            EstaCargando = true;

            AlarmaActivaDto? actualizado = await _api.CambiarEstadoAsync(id, estadoDestino);

            Seleccionada.Estado = actualizado?.EstadoActivacion ?? estadoDestino;

            // Recarga desde servidor (refresca lista filtrada + estadísticas globales).
            await CargarAsync();
            RefrescarAcciones();

            _ = MostrarMensajeAsync($"Activación #{id} → {Seleccionada.EstadoVisual}.", ColorCorrecto);
        }
        catch (Exception ex)
        {
            _ = MostrarMensajeAsync(ex.Message, ColorError);
        }
        finally
        {
            EstaCargando = false;
        }
    }

    private bool PuedeGestionar()
    {
        return Seleccionada != null && !Seleccionada.EsTerminal;
    }

    /// <summary>Puebla el combo de urbanizaciones con las opciones del servidor
    /// (todas, no solo la página), preservando la selección.</summary>
    private void ActualizarUrbanizacionesFiltro(System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<string>> opciones)
    {
        if (opciones == null
            || !opciones.TryGetValue("urbanizaciones", out System.Collections.Generic.List<string>? nombres))
        {
            return;
        }

        string actual = UrbanizacionFiltro;

        _actualizandoCombo = true;
        UrbanizacionesFiltro.Clear();
        UrbanizacionesFiltro.Add("Todas");
        foreach (string nombre in nombres)
        {
            UrbanizacionesFiltro.Add(nombre);
        }
        _actualizandoCombo = false;

        _urbanizacionFiltro = UrbanizacionesFiltro.Contains(actual) ? actual : "Todas";
        OnPropertyChanged(nameof(UrbanizacionFiltro));
    }

    // Los filtros se aplican en SERVIDOR: cualquier cambio recarga desde la 1ª página.
    private void AplicarFiltros()
    {
        _paginaActual = 0;
        _ = CargarAsync();
    }

    private void LimpiarFiltros()
    {
        _paginaActual = 0;
        _estadoFiltro = "Todos";
        OnPropertyChanged(nameof(EstadoFiltro));
        _urbanizacionFiltro = "Todas";
        OnPropertyChanged(nameof(UrbanizacionFiltro));
        _textoBusqueda = string.Empty;
        OnPropertyChanged(nameof(TextoBusqueda));
        _ = CargarAsync();
    }

    private void RefrescarTotales()
    {
        OnPropertyChanged(nameof(TotalActivaciones));
        OnPropertyChanged(nameof(TotalRecibidas));
        OnPropertyChanged(nameof(TotalEnProceso));
        OnPropertyChanged(nameof(TotalTerminadas));
        OnPropertyChanged(nameof(TextoMostrando));
        RefrescarPaginacion();
    }

    private void RefrescarAcciones()
    {
        OnPropertyChanged(nameof(MostrarGestionEstado));
        (VerificarCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (ConfirmarCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (EnCursoCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (MarcarFalsaCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (ResolverCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (AbrirCrearIncidenciaCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (AccionIncidenciaCommand as RelayCommand)?.RaiseCanExecuteChanged();
        OnPropertyChanged(nameof(IncidenciaEncabezado));
        OnPropertyChanged(nameof(TieneIncidenciaAsociada));
        OnPropertyChanged(nameof(TextoBotonIncidencia));
    }

    private async Task RecargarIncidenciasAsociadasAsync()
    {
        try
        {
            List<IncidenciaDto> incidencias = await _incidenciasApi.GetIncidenciasAsync();
            _incidenciaPorEvento.Clear();
            foreach (IncidenciaDto i in incidencias)
            {
                if (i.Evento != null)
                {
                    _incidenciaPorEvento[i.Evento.Id] = i.Id;
                }
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("Incidencias asociadas a activaciones", ex);
        }

        // Etiqueta cada activación con su incidencia (o ninguna).
        foreach (ActivacionItem item in Activaciones)
        {
            item.IncidenciaAsociadaId = _incidenciaPorEvento.TryGetValue(item.Id, out long incId) ? incId : (long?)null;
        }
        foreach (ActivacionItem item in ActivacionesFiltradas)
        {
            item.IncidenciaAsociadaId = _incidenciaPorEvento.TryGetValue(item.Id, out long incId) ? incId : (long?)null;
        }
        if (Seleccionada != null)
        {
            Seleccionada.IncidenciaAsociadaId = _incidenciaPorEvento.TryGetValue(Seleccionada.Id, out long incId)
                ? incId
                : (long?)null;
        }
    }

    private void EjecutarAccionIncidencia()
    {
        if (Seleccionada == null)
        {
            return;
        }

        if (TieneIncidenciaAsociada)
        {
            _navigation.PedirIncidencia(Seleccionada.IncidenciaAsociadaId!.Value);
        }
        else
        {
            AbrirCrearIncidencia();
        }
    }

    private void AbrirCrearIncidencia()
    {
        if (Seleccionada == null)
        {
            return;
        }

        DescripcionIncidencia = string.Empty;
        MensajeIncidencia = string.Empty;
        OnPropertyChanged(nameof(IncidenciaEncabezado));
        MostrarFormIncidencia = true;
    }

    private async Task GuardarIncidenciaAsync()
    {
        ActivacionItem? actual = Seleccionada;
        if (actual == null)
        {
            return;
        }

        long? zonaId = actual.Alarma?.Zona?.Id;
        if (zonaId == null || zonaId == 0)
        {
            MensajeIncidencia = "La activación no tiene una zona asociada; no se puede crear la incidencia.";
            return;
        }

        try
        {
            IncidenciaDto? creada = await _api.CrearIncidenciaAsync(new IncidenciaCreateRequest
            {
                EventoId = actual.Id,
                ZonaId = zonaId.Value,
                Tipo = "ALARMA_ACTIVA",
                Descripcion = string.IsNullOrWhiteSpace(DescripcionIncidencia) ? null : DescripcionIncidencia.Trim(),
                AutoAsignada = false
            });
            if (creada != null)
            {
                _incidenciaPorEvento[actual.Id] = creada.Id;
                actual.IncidenciaAsociadaId = creada.Id;
            }
            OnPropertyChanged(nameof(TieneIncidenciaAsociada));
            OnPropertyChanged(nameof(TextoBotonIncidencia));

            MostrarFormIncidencia = false;
            await MostrarMensajeAsync($"Incidencia creada a partir de la activación #{actual.Id}.", ColorCorrecto);
        }
        catch (Exception ex)
        {
            NotificationService.Error("No se pudo crear la incidencia", ex.Message);
        }
    }

    private Task MostrarMensajeAsync(string mensaje, IBrush color)
    {
        if (ReferenceEquals(color, ColorError))
            NotificationService.Error("Operación no completada", mensaje);
        else if (ReferenceEquals(color, ColorAviso))
            NotificationService.Aviso("Aviso", mensaje);
        else
            NotificationService.Exito("Operación realizada", mensaje);
        return Task.CompletedTask;
    }

    public override void Dispose()
    {
        _alarmEvents.ActivacionRecibida -= OnActivacionRecibida;
        base.Dispose();
        GC.SuppressFinalize(this);
    }
}

public class ActivacionItem : ViewModelBase
{
    private readonly AlarmaActivaDto _dto;
    private string _estado;
    private long? _incidenciaAsociadaId;

    public ActivacionItem(AlarmaActivaDto dto)
    {
        _dto = dto;
        _estado = string.IsNullOrWhiteSpace(dto.EstadoActivacion) ? "RECIBIDA" : dto.EstadoActivacion!;
    }

    public long Id => _dto.Id;

    /// <summary>Id de la incidencia creada a partir de esta activación (si existe).</summary>
    public long? IncidenciaAsociadaId
    {
        get => _incidenciaAsociadaId;
        set
        {
            if (SetProperty(ref _incidenciaAsociadaId, value))
            {
                OnPropertyChanged(nameof(IncidenciaAsociadaVisual));
            }
        }
    }

    public string IncidenciaAsociadaVisual => _incidenciaAsociadaId != null ? $"INC-{_incidenciaAsociadaId}" : "—";

    public AlarmaDto? Alarma => _dto.Alarma;

    public string Tipo => Alarma == null || string.IsNullOrWhiteSpace(Alarma.TipoVisual) ? "Alarma" : Alarma.TipoVisual;

    public string Urbanizacion => string.IsNullOrWhiteSpace(Alarma?.NombreUrbanizacion) ? "-" : Alarma!.NombreUrbanizacion;

    public string Zona => string.IsNullOrWhiteSpace(Alarma?.NombreZona) ? "-" : Alarma!.NombreZona;

    public string Coordenadas => Alarma?.CoordenadasVisual ?? "-";

    public string Fecha => FormatearFecha(_dto.Momento);

    public string Hora => FormatearHora(_dto.Momento);

    public string MomentoVisual => FormatearFechaHora(_dto.Momento);

    public string UltimoDisparoVisual => FormatearFechaHora(_dto.UltimoDisparo);

    public string MomentoOrden => _dto.Momento ?? string.Empty;

    public string Codigo => $"ACT-{Id}";

    public string Estado
    {
        get => _estado;
        set
        {
            if (SetProperty(ref _estado, value))
            {
                OnPropertyChanged(nameof(EstadoVisual));
                OnPropertyChanged(nameof(EsTerminal));
                OnPropertyChanged(nameof(EstadoFg));
                OnPropertyChanged(nameof(EstadoBg));
                OnPropertyChanged(nameof(EstadoBorde));
            }
        }
    }

    public bool EsTerminal => _estado is "FALSA" or "RESUELTA";

    public string EstadoVisual => TextosDominio.Mostrar(_estado);

    public IBrush EstadoFg => Paleta.Brocha(_estado switch
    {
        "RECIBIDA" => "#EF4444",
        "VERIFICANDO" => "#F59E0B",
        "CONFIRMADA" => "#FB923C",
        "EN_CURSO" => "#60A5FA",
        "FALSA" => "#94A3B8",
        "RESUELTA" => "#10B981",
        _ => "#94A3B8"
    });

    public IBrush EstadoBg => Paleta.Brocha(_estado switch
    {
        "RECIBIDA" => "#33EF4444",
        "VERIFICANDO" => "#33F59E0B",
        "CONFIRMADA" => "#33FB923C",
        "EN_CURSO" => "#3360A5FA",
        "FALSA" => "#1A94A3B8",
        "RESUELTA" => "#3310B981",
        _ => "#1A94A3B8"
    });

    public IBrush EstadoBorde => Paleta.Brocha(_estado switch
    {
        "RECIBIDA" => "#99EF4444",
        "VERIFICANDO" => "#99F59E0B",
        "CONFIRMADA" => "#99FB923C",
        "EN_CURSO" => "#9960A5FA",
        "FALSA" => "#6694A3B8",
        "RESUELTA" => "#9910B981",
        _ => "#6694A3B8"
    });

    private static string FormatearFecha(string? iso)
    {
        return FechaHoraApp.Formatear(iso, "dd/MM/yyyy");
    }

    private static string FormatearHora(string? iso)
    {
        return FechaHoraApp.Formatear(iso, "HH:mm:ss");
    }

    private static string FormatearFechaHora(string? iso)
    {
        return FechaHoraApp.Formatear(iso, "dd/MM/yyyy HH:mm:ss");
    }
}
