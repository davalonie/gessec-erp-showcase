using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Globalization;
using System.Threading;
using System.Linq;
using Avalonia.Media;
using centralita.Core.Services;
using centralita.Core.Models;
using centralita.Core.ViewModels;
using centralita.Modules.Incidencias.Services;
using centralita.Modules.Patrullas.Services;
using centralita.Modules.Urbanizaciones.Services;
using centralita.ViewModels;

namespace centralita.Modules.Incidencias.ViewModels;

public class IncidenciasViewModel : ListadoPaginadoViewModel<IncidenciaItem>
{
    private readonly IncidenciasApiService _api;
    private readonly PatrullasApiService _patrullasApi;
    private readonly INavigationBus _navigation;
    private readonly IApplicationClock _clock;
    private readonly Dictionary<int, DateTime> _avisosSlaMostrados = new();

    private IncidenciaItem? _seleccionada;

    // ---- Acciones ----
    private bool _mostrarFormPatrulla;
    private PatrullaOpcion? _patrullaSeleccionada;
    private string _mensajeAccion = string.Empty;
    private bool _mensajeAccionVisible;

    private static readonly OpcionFiltro Todos = new(null, "Todos");
    private static readonly OpcionFiltro Todas = new(null, "Todas");
    private OpcionFiltro _estadoFiltro = Todos;
    private OpcionFiltro _prioridadFiltro = Todas;
    private OpcionFiltro _tipoFiltro = Todos;
    private string _textoBusqueda = string.Empty;
    private long? _idBusquedaExacta;
    private long _versionCarga;


    // Totales globales (toda la BD) para las tarjetas.
    private int _totalAbiertas;
    private int _totalEnAtencion;
    private int _totalResueltas;
    private int _totalPrioridadAlta;

    public IncidenciasViewModel(IncidenciasApiService api, PatrullasApiService patrullasApi, INavigationBus navigation,IApplicationClock clock)
    {
        _api = api;
        _patrullasApi = patrullasApi;
        _navigation = navigation;
        _clock = clock;
        IncidenciasFiltradas = new ObservableCollection<IncidenciaItem>();

        EstadosFiltro = new ObservableCollection<OpcionFiltro>
        {
            Todos, new("Pendiente", "Pendiente"), new("En atención", "En atención"), new("Resuelta", "Resuelta"),
            new("Cancelada", "Cancelada")
        };
        PrioridadesFiltro = new ObservableCollection<OpcionFiltro>
        {
            Todas, new("ALTA", "Alta"), new("MEDIA", "Media"), new("BAJA", "Baja")
        };
        TiposFiltro = new ObservableCollection<OpcionFiltro>
        {
            Todos, new("ACCIDENTE", "Accidente"), new("INUNDACION", "Inundación"),
            new("SOLICITUD_ASISTENCIA", "Solicitud de asistencia"), new("ALARMA_ACTIVA", "Alarma activa"),
            new("OTRO", "Otro")
        };

        PatrullasAsignables = new ObservableCollection<PatrullaOpcion>();

        LimpiarFiltrosCommand = new RelayCommand(LimpiarFiltros);

        AbrirAsignarPatrullaCommand = new AsyncRelayCommand(AbrirAsignarPatrullaAsync, () => Seleccionada != null);
        CancelarAsignarPatrullaCommand = new RelayCommand(() => MostrarFormPatrulla = false);
        GuardarAsignarPatrullaCommand = new AsyncRelayCommand(GuardarAsignarPatrullaAsync);
        MarcarResueltaCommand = new RelayCommand(
            AbrirResolucion,
            PuedeEditarSeleccionada);
        CancelarResolucionCommand = new RelayCommand(CancelarResolucion);
        ConfirmarResolucionCommand = new AsyncRelayCommand(MarcarResueltaAsync);
        AbrirCancelacionCommand = new RelayCommand(AbrirCancelacion, PuedeEditarSeleccionada);
        CerrarCancelacionCommand = new RelayCommand(CerrarCancelacion);
        ConfirmarCancelacionCommand = new AsyncRelayCommand(CancelarIncidenciaAsync);
        VerEventoOrigenCommand = new RelayCommand(VerEventoOrigen, () => Seleccionada?.TieneEventoOrigen == true);

        PonerPrioridadAltaCommand = new AsyncRelayCommand(() => CambiarPrioridadAsync("ALTA"), PuedeEditarSeleccionada);
        PonerPrioridadMediaCommand = new AsyncRelayCommand(() => CambiarPrioridadAsync("MEDIA"), PuedeEditarSeleccionada);
        PonerPrioridadBajaCommand = new AsyncRelayCommand(() => CambiarPrioridadAsync("BAJA"), PuedeEditarSeleccionada);
    }

    public ObservableCollection<PatrullaOpcion> PatrullasAsignables { get; }

    public ICommand PonerPrioridadAltaCommand { get; }
    public ICommand PonerPrioridadMediaCommand { get; }
    public ICommand PonerPrioridadBajaCommand { get; }

    public ICommand AbrirAsignarPatrullaCommand { get; }
    public ICommand CancelarAsignarPatrullaCommand { get; }
    public ICommand GuardarAsignarPatrullaCommand { get; }
    public ICommand MarcarResueltaCommand { get; }
    public ICommand CancelarResolucionCommand { get; }
    public ICommand ConfirmarResolucionCommand { get; }
    public ICommand AbrirCancelacionCommand { get; }
    public ICommand CerrarCancelacionCommand { get; }
    public ICommand ConfirmarCancelacionCommand { get; }
    public ICommand VerEventoOrigenCommand { get; }

    private bool _mostrarConfirmacionResolucion;
    public bool MostrarConfirmacionResolucion
    {
        get => _mostrarConfirmacionResolucion;
        set => SetProperty(ref _mostrarConfirmacionResolucion, value);
    }
    public string TextoConfirmacionResolucion => Seleccionada == null
        ? "La incidencia se marcará como resuelta."
        : $"La incidencia INC-{Seleccionada.Id} se marcará como resuelta y dejará de admitir cambios operativos.";
    private string _informeResolucion = string.Empty;
    public string InformeResolucion
    {
        get => _informeResolucion;
        set => SetProperty(ref _informeResolucion, value);
    }
    private string _errorResolucion = string.Empty;
    public string ErrorResolucion
    {
        get => _errorResolucion;
        set
        {
            if (SetProperty(ref _errorResolucion, value))
                OnPropertyChanged(nameof(HayErrorResolucion));
        }
    }
    public bool HayErrorResolucion => !string.IsNullOrWhiteSpace(ErrorResolucion);

    private bool _mostrarConfirmacionCancelacion;
    public bool MostrarConfirmacionCancelacion { get=>_mostrarConfirmacionCancelacion;set=>SetProperty(ref _mostrarConfirmacionCancelacion,value); }
    private string _motivoCancelacion=string.Empty;
    public string MotivoCancelacion { get=>_motivoCancelacion;set=>SetProperty(ref _motivoCancelacion,value); }
    private string _errorCancelacion=string.Empty;
    public string ErrorCancelacion { get=>_errorCancelacion;set{if(SetProperty(ref _errorCancelacion,value))OnPropertyChanged(nameof(HayErrorCancelacion));} }
    public bool HayErrorCancelacion=>!string.IsNullOrWhiteSpace(ErrorCancelacion);
    public string TextoConfirmacionCancelacion=>Seleccionada is null?"La incidencia se cancelará.":$"La incidencia INC-{Seleccionada.Id} se cancelará y dejará de admitir cambios operativos.";

    public bool MostrarFormPatrulla { get => _mostrarFormPatrulla; set => SetProperty(ref _mostrarFormPatrulla, value); }
    public PatrullaOpcion? PatrullaSeleccionada { get => _patrullaSeleccionada; set => SetProperty(ref _patrullaSeleccionada, value); }
    public string MensajeAccion
    {
        get => _mensajeAccion;
        set { if (SetProperty(ref _mensajeAccion, value)) MensajeAccionVisible = !string.IsNullOrWhiteSpace(value); }
    }
    public bool MensajeAccionVisible { get => _mensajeAccionVisible; set => SetProperty(ref _mensajeAccionVisible, value); }

    public string AsignarPatrullaEncabezado =>
        Seleccionada != null ? $"Incidencia {Seleccionada.Codigo}" : "Incidencia";

    public async Task CargarAsync()
    {
        long version = Interlocked.Increment(ref _versionCarga);
        int? seleccionAnterior = Seleccionada?.Id;
        try
        {
            string? busqueda = string.IsNullOrWhiteSpace(TextoBusqueda) ? null : TextoBusqueda.Trim();
            string? estado = EstadoFiltro.Codigo;
            string? prioridad = PrioridadFiltro.Codigo;
            string? tipo = TipoFiltro.Codigo;

            // Filtros y paginación en servidor; estadísticas embebidas.
            IncidenciaListadoRespuesta r =
                await _api.GetListadoAsync(_paginaActual, TamanoPagina, busqueda, estado, prioridad, tipo,
                    _idBusquedaExacta);

            if (version != Interlocked.Read(ref _versionCarga)) return;
            if (r.Content.Count == 0 && _paginaActual > 0) { _paginaActual--; await CargarAsync(); return; }

            _totalPaginas = r.TotalPages;
            _totalElementos = r.TotalElements;
            _totalAbiertas = (int)r.Estadisticas.Abiertas;
            _totalPrioridadAlta = (int)r.Estadisticas.PrioridadAlta;
            _totalEnAtencion = (int)r.Estadisticas.EnAtencion;
            _totalResueltas = (int)r.Estadisticas.Resueltas;

            IncidenciasFiltradas.Clear();
            List<IncidenciaItem> items = new();
            foreach (IncidenciaDto dto in r.Content)
            {
                IncidenciaItem item = MapearItem(dto,
                    dto.TiempoRespuestaObjetivoMinutos ?? ObtenerObjetivoGlobal());
                items.Add(item);
                AvisarSla(item);
            }
            foreach (IncidenciaItem item in items) IncidenciasFiltradas.Add(item);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            if (version != Interlocked.Read(ref _versionCarga)) return;
            AppLog.Error("Carga de incidencias", ex);
            NotificationService.Error("No se pudieron cargar las incidencias", ex.Message);
            IncidenciasFiltradas.Clear();
            _totalPaginas = 0;
            _totalElementos = 0;
            _totalAbiertas = _totalEnAtencion = _totalResueltas = _totalPrioridadAlta = 0;
        }

        Seleccionada = BuscarIncidencia(seleccionAnterior) ?? (IncidenciasFiltradas.Count > 0 ? IncidenciasFiltradas[0] : null);
        RefrescarTotales();
    }

    private IncidenciaItem? BuscarIncidencia(int? id)
    {
        if (!id.HasValue) return null;
        foreach (IncidenciaItem item in IncidenciasFiltradas) if (item.Id == id.Value) return item;
        return null;
    }

    private IncidenciaItem MapearItem(IncidenciaDto dto, int objetivoMinutos)
    {
        bool asignada = dto.Patrulla != null;
        return new IncidenciaItem
        {
            Ahora = _clock.Now,
            Id = (int)dto.Id,
            EventoId = dto.Evento?.Id ?? 0,
            UrbanizacionId = dto.Zona?.Urbanizacion?.Id ?? 0,
            Fecha = FormatearFecha(dto.Evento?.Momento),
            Hora = FormatearHora(dto.Evento?.Momento),
            Tipo = MapearTipo(dto.Tipo),
            Urbanizacion = string.IsNullOrWhiteSpace(dto.Zona?.Urbanizacion?.Nombre) ? "-" : dto.Zona!.Urbanizacion!.Nombre,
            Direccion = Direccion(dto),
            Patrulla = asignada ? $"P-{dto.Patrulla!.Id:00}" : "Sin asignar",
            Estado = dto.Estado is not null
                ? TextosDominio.Mostrar(dto.Estado)
                : TextosDominio.Mostrar(asignada ? "EN_ATENCION" : "PENDIENTE"),
            MomentoRecepcion = FormatearFechaHora(dto.MomentoAceptacionAlerta),
            MomentoLlegada = FormatearFechaHora(dto.MomentoLlegadaLugar),
            Descripcion = dto.Descripcion ?? string.Empty,
            Prioridad = MapearPrioridad(dto.Prioridad),
            Origen = string.IsNullOrWhiteSpace(dto.Origen) ? "Evento" : dto.Origen!,
            Notificante = string.IsNullOrWhiteSpace(dto.Notificante) ? "Sistema" : dto.Notificante!
            ,MomentoEventoIso = dto.Evento?.Momento
            ,MomentoLlegadaIso = dto.MomentoLlegadaLugar
            ,InformeResolucion = dto.InformeResolucion ?? string.Empty
            ,TiempoRespuestaObjetivoMinutos = objetivoMinutos
        };
    }

    private static int ObtenerObjetivoGlobal() =>
        int.TryParse(ConfiguracionApp.Cargar().TiempoRespuestaObjetivo, out int minutos) && minutos > 0
            ? minutos : 15;

    private void AvisarSla(IncidenciaItem item)
    {
        DateTime ahora = DateTime.UtcNow;
        foreach (int id in _avisosSlaMostrados.Where(x => ahora - x.Value > TimeSpan.FromHours(1))
                     .Select(x => x.Key).ToList()) _avisosSlaMostrados.Remove(id);
        if (!item.SlaIncumplido || item.Estado is "Resuelta" or "Cancelada") return;
        if (_avisosSlaMostrados.TryGetValue(item.Id, out DateTime ultimo)
                && ahora - ultimo < TimeSpan.FromMinutes(30)) return;
        if (_avisosSlaMostrados.Count >= 20) return;
        _avisosSlaMostrados[item.Id] = ahora;
        NotificationService.Aviso("Tiempo de respuesta superado",
            $"{item.Codigo} lleva {item.TiempoTranscurridoMinutos} minutos abierta; objetivo: {item.TiempoRespuestaObjetivoMinutos} minutos.",
            "incidencia", item.Id);
    }

    public async Task AbrirPorIdAsync(long incidenciaId)
    {
        InvalidarCarga();
        _paginaActual = 0;
        _estadoFiltro = Todos;
        _prioridadFiltro = Todas;
        _tipoFiltro = Todos;
        _idBusquedaExacta = incidenciaId;
        _textoBusqueda = incidenciaId.ToString(CultureInfo.InvariantCulture);
        OnPropertyChanged(nameof(EstadoFiltro));
        OnPropertyChanged(nameof(PrioridadFiltro));
        OnPropertyChanged(nameof(TipoFiltro));
        OnPropertyChanged(nameof(TextoBusqueda));

        await CargarAsync();
        ReseleccionarPorId(incidenciaId);
    }

    public async Task AbrirPorEventoAsync(long eventoId)
    {
        IncidenciaDto? asociada = await _api.GetPorEventoAsync(eventoId);
        if (asociada == null)
        {
            NotificationService.Aviso("Sin incidencia asociada",
                $"La activación ACT-{eventoId} no tiene una incidencia vinculada.");
            return;
        }

        await AbrirPorIdAsync(asociada.Id);
    }

    private static string MapearPrioridad(string? prioridad) => prioridad switch
    {
        "ALTA" => "Alta",
        "MEDIA" => "Media",
        "BAJA" => "Baja",
        _ => "Media"
    };

    private static string Direccion(IncidenciaDto dto)
    {
        if (!string.IsNullOrWhiteSpace(dto.Zona?.Direccion)) return dto.Zona!.Direccion!;
        if (!string.IsNullOrWhiteSpace(dto.Zona?.Descripcion)) return dto.Zona!.Descripcion!;
        if (!string.IsNullOrWhiteSpace(dto.DescripcionZona)) return dto.DescripcionZona!;
        return "-";
    }

    private static string MapearTipo(string? tipo) => tipo switch
    {
        "ACCIDENTE" => "Accidente",
        "INUNDACION" => "Inundación",
        "SOLICITUD_ASISTENCIA" => "Solicitud de asistencia",
        "ALARMA_ACTIVA" => "Alarma activa",
        "OTRO" => "Otro",
        _ => tipo ?? "-"
    };

    private static string FormatearFecha(string? iso) =>
        FechaHoraApp.Formatear(iso, "dd/MM/yyyy");

    private static string FormatearHora(string? iso) =>
        FechaHoraApp.Formatear(iso, "HH:mm");

    private static string FormatearFechaHora(string? iso) =>
        FechaHoraApp.Formatear(iso, "dd/MM HH:mm", "Pendiente");

    public ObservableCollection<IncidenciaItem> IncidenciasFiltradas { get; }

    public ObservableCollection<OpcionFiltro> EstadosFiltro { get; }

    public ObservableCollection<OpcionFiltro> PrioridadesFiltro { get; }

    public ObservableCollection<OpcionFiltro> TiposFiltro { get; }

    public ICommand LimpiarFiltrosCommand { get; }

    public IncidenciaItem? Seleccionada
    {
        get => _seleccionada;
        set
        {
            if (SetProperty(ref _seleccionada, value))
            {
                OnPropertyChanged(nameof(HaySeleccion));
                OnPropertyChanged(nameof(SeleccionadaResuelta));
                OnPropertyChanged(nameof(AsignarPatrullaEncabezado));
                (AbrirAsignarPatrullaCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
                (MarcarResueltaCommand as RelayCommand)?.RaiseCanExecuteChanged();
                (AbrirCancelacionCommand as RelayCommand)?.RaiseCanExecuteChanged();
                OnPropertyChanged(nameof(TextoConfirmacionResolucion));
                OnPropertyChanged(nameof(TextoConfirmacionCancelacion));
                (VerEventoOrigenCommand as RelayCommand)?.RaiseCanExecuteChanged();
                (PonerPrioridadAltaCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
                (PonerPrioridadMediaCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
                (PonerPrioridadBajaCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public bool HaySeleccion => Seleccionada != null;

    public bool SeleccionadaResuelta => Seleccionada != null && Seleccionada.Estado is "Resuelta" or "Cancelada";

    private async Task AbrirAsignarPatrullaAsync()
    {
        if (Seleccionada == null)
        {
            return;
        }

        MensajeAccion = string.Empty;
        PatrullasAsignables.Clear();
        MostrarFormPatrulla = true;

        try
        {
            string? urbanizacion = Seleccionada.UrbanizacionId == 0
                ? null
                : Seleccionada.Urbanizacion;
            PatrullaListadoRespuesta respuesta = await _patrullasApi.GetListadoAsync(
                0, 200, null, null, urbanizacion, "En servicio libre");

            foreach (PatrullaDto p in respuesta.Content)
            {
                string jefe = p.VigilanteJefe != null ? $"{p.VigilanteJefe.Nombre} {p.VigilanteJefe.Apellidos}".Trim() : "Sin jefe";
                string urb = string.IsNullOrWhiteSpace(p.Urbanizacion?.Nombre) ? "-" : p.Urbanizacion!.Nombre;
                PatrullasAsignables.Add(new PatrullaOpcion(p.Id, $"P-{p.Id:00} · {jefe} · {urb}"));
            }

            PatrullaSeleccionada = PatrullasAsignables.Count > 0 ? PatrullasAsignables[0] : null;

            if (PatrullasAsignables.Count == 0)
            {
                MensajeAccion = "No hay patrullas disponibles en la urbanización de la incidencia.";
            }
        }
        catch (Exception ex)
        {
            MensajeAccion = $"No se pudieron cargar las patrullas: {ex.Message}";
        }
    }

    private async Task GuardarAsignarPatrullaAsync()
    {
        if (Seleccionada == null || PatrullaSeleccionada == null)
        {
            MensajeAccion = "Selecciona una patrulla.";
            return;
        }

        long incidenciaId = Seleccionada.Id;

        try
        {
            await _api.AsignarPatrullaAsync(incidenciaId, PatrullaSeleccionada.Id);
            MostrarFormPatrulla = false;
            await CargarAsync();
            ReseleccionarPorId(incidenciaId);
        }
        catch (Exception ex)
        {
            MensajeAccion = ex.Message;
        }
    }

    private async Task MarcarResueltaAsync()
    {
        if (Seleccionada == null)
        {
            return;
        }

        string informe = InformeResolucion.Trim();
        if (string.IsNullOrWhiteSpace(informe))
        {
            ErrorResolucion = "Escribe el informe de resolución antes de cerrar la incidencia.";
            return;
        }
        if (informe.Length > 2000)
        {
            ErrorResolucion = "El informe de resolución no puede superar los 2000 caracteres.";
            return;
        }

        long incidenciaId = Seleccionada.Id;
        try
        {
            IncidenciaDto? actualizada = await _api.MarcarResueltaAsync(incidenciaId, informe);
            MostrarConfirmacionResolucion = false;
            if (actualizada != null)
            {
                IncidenciaItem resuelta = MapearItem(actualizada,
                    actualizada.TiempoRespuestaObjetivoMinutos ?? ObtenerObjetivoGlobal());
                int indice = IncidenciasFiltradas.IndexOf(Seleccionada);
                if (EstadoFiltro.Codigo is "Pendiente" or "En atención")
                {
                    IncidenciasFiltradas.Remove(Seleccionada);
                    Seleccionada = IncidenciasFiltradas.Count > 0 ? IncidenciasFiltradas[0] : null;
                    _totalElementos = Math.Max(0, _totalElementos - 1);
                }
                else if (indice >= 0)
                {
                    IncidenciasFiltradas[indice] = resuelta;
                    Seleccionada = resuelta;
                }
                _totalResueltas++;
                if (resuelta.Patrulla == "Sin asignar") _totalAbiertas = Math.Max(0, _totalAbiertas - 1);
                else _totalEnAtencion = Math.Max(0, _totalEnAtencion - 1);
                RefrescarTotales();
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("Resolución de incidencia", ex);
            NotificationService.Error("No se pudo resolver la incidencia", ex.Message);
        }
    }

    private void AbrirResolucion()
    {
        InformeResolucion = string.Empty;
        ErrorResolucion = string.Empty;
        MostrarConfirmacionResolucion = true;
    }

    private void CancelarResolucion()
    {
        MostrarConfirmacionResolucion = false;
        InformeResolucion = string.Empty;
        ErrorResolucion = string.Empty;
    }

    private void AbrirCancelacion()
    {
        MotivoCancelacion=string.Empty;
        ErrorCancelacion=string.Empty;
        MostrarConfirmacionCancelacion=true;
    }

    private void CerrarCancelacion()
    {
        MostrarConfirmacionCancelacion=false;
        MotivoCancelacion=string.Empty;
        ErrorCancelacion=string.Empty;
    }

    private async Task CancelarIncidenciaAsync()
    {
        if(Seleccionada is null)return;
        string motivo=MotivoCancelacion.Trim();
        if(string.IsNullOrWhiteSpace(motivo)){ErrorCancelacion="Indica el motivo de la cancelación.";return;}
        if(motivo.Length>500){ErrorCancelacion="El motivo no puede superar los 500 caracteres.";return;}
        long id=Seleccionada.Id;
        try
        {
            await _api.CancelarAsync(id,motivo);
            CerrarCancelacion();
            await CargarAsync();
            ReseleccionarPorId(id);
            NotificationService.Exito("Incidencia cancelada",$"La incidencia INC-{id} se ha cancelado.");
        }
        catch(Exception ex)
        {
            AppLog.Error("Cancelación de incidencia",ex);
            ErrorCancelacion=ex.Message;
        }
    }

    private void VerEventoOrigen()
    {
        if (Seleccionada == null || !Seleccionada.TieneEventoOrigen) return;

        if (Seleccionada.EsOrigenAlarma)
            _navigation.PedirActivacion(Seleccionada.EventoId);
        else if (Seleccionada.EsOrigenLlamada)
            _navigation.PedirLlamada(Seleccionada.EventoId);
    }

    // Una incidencia resuelta queda cerrada: no se puede cambiar (backend lo rechaza).
    private bool PuedeEditarSeleccionada() => Seleccionada != null && Seleccionada.Estado is not ("Resuelta" or "Cancelada");

    private async Task CambiarPrioridadAsync(string prioridad)
    {
        if (!PuedeEditarSeleccionada()) return;
        long id = Seleccionada!.Id;
        try
        {
            await _api.CambiarPrioridadAsync(id, prioridad);
            await CargarAsync();
            ReseleccionarPorId(id);
            MensajeAccion = $"Prioridad cambiada a {prioridad.ToLowerInvariant()}.";
        }
        catch (Exception ex)
        {
            MensajeAccion = ex.Message;
        }
    }

    private void ReseleccionarPorId(long id)
    {
        foreach (IncidenciaItem i in IncidenciasFiltradas)
        {
            if (i.Id == (int)id)
            {
                Seleccionada = i;
                return;
            }
        }
    }

    /// <summary>Selecciona la incidencia asociada a un evento (activación), quitando filtros para asegurar visibilidad.</summary>
    public void SeleccionarPorEvento(long eventoId)
    {
        IncidenciaItem? encontrada = null;
        foreach (IncidenciaItem i in IncidenciasFiltradas)
        {
            if (i.EventoId == eventoId)
            {
                encontrada = i;
                break;
            }
        }

        if (encontrada == null)
        {
            return;
        }

        EstadoFiltro = Todos;
        PrioridadFiltro = Todas;
        TipoFiltro = Todos;
        TextoBusqueda = string.Empty;

        Seleccionada = encontrada;
    }

    public OpcionFiltro EstadoFiltro
    {
        get => _estadoFiltro;
        set { if (SetProperty(ref _estadoFiltro, value)) { InvalidarCarga(); AplicarFiltros(); } }
    }

    public OpcionFiltro PrioridadFiltro
    {
        get => _prioridadFiltro;
        set { if (SetProperty(ref _prioridadFiltro, value)) { InvalidarCarga(); AplicarFiltros(); } }
    }

    public OpcionFiltro TipoFiltro
    {
        get => _tipoFiltro;
        set { if (SetProperty(ref _tipoFiltro, value)) { InvalidarCarga(); AplicarFiltros(); } }
    }

    public string TextoBusqueda
    {
        get => _textoBusqueda;
        set
        {
            if (SetProperty(ref _textoBusqueda, value))
            {
                _idBusquedaExacta = null;
                InvalidarCarga();
                DispararBusquedaConRetardo();
            }
        }
    }

    protected override Task RecargarAsync() => CargarAsync();

    public int TotalAbiertas => _totalAbiertas;

    public int TotalEnAtencion => _totalEnAtencion;

    public int TotalResueltas => _totalResueltas;

    public int TotalPrioridadAlta => _totalPrioridadAlta;

    public string TextoMostrando =>
        _totalPaginas > 1
            ? $"Página {_paginaActual + 1} de {_totalPaginas} · {_totalElementos} incidencias"
            : $"{IncidenciasFiltradas.Count} incidencias";

    private int Contar(string estado)
    {
        int total = 0;
        foreach (IncidenciaItem i in IncidenciasFiltradas)
        {
            if (i.Estado == estado)
            {
                total++;
            }
        }
        return total;
    }

    // Los filtros se aplican en SERVIDOR: cualquier cambio recarga desde la 1ª página.
    private void AplicarFiltros()
    {
        _paginaActual = 0;
        _ = CargarAsync();
    }

    private void InvalidarCarga() => Interlocked.Increment(ref _versionCarga);

    private void LimpiarFiltros()
    {
        InvalidarCarga();
        _paginaActual = 0;
        _estadoFiltro = Todos;
        OnPropertyChanged(nameof(EstadoFiltro));
        _prioridadFiltro = Todas;
        OnPropertyChanged(nameof(PrioridadFiltro));
        _tipoFiltro = Todos;
        OnPropertyChanged(nameof(TipoFiltro));
        _idBusquedaExacta = null;
        _textoBusqueda = string.Empty;
        OnPropertyChanged(nameof(TextoBusqueda));
        _ = CargarAsync();
    }

    private void RefrescarTotales()
    {
        OnPropertyChanged(nameof(TotalAbiertas));
        OnPropertyChanged(nameof(TotalEnAtencion));
        OnPropertyChanged(nameof(TotalResueltas));
        OnPropertyChanged(nameof(TotalPrioridadAlta));
        OnPropertyChanged(nameof(TextoMostrando));
        RefrescarPaginacion();
    }
}

public class IncidenciaItem
{
    public int Id { get; set; }

    public string InformeResolucion { get; set; } = string.Empty;
    public bool TieneInformeResolucion => !string.IsNullOrWhiteSpace(InformeResolucion);

    public long EventoId { get; set; }

    public long UrbanizacionId { get; set; }

    public string Fecha { get; set; } = string.Empty;

    public string Hora { get; set; } = string.Empty;

    public string Tipo { get; set; } = string.Empty;

    public string Origen { get; set; } = string.Empty;

    public string Notificante { get; set; } = string.Empty;

    public string Urbanizacion { get; set; } = string.Empty;

    public string Direccion { get; set; } = string.Empty;

    public string Patrulla { get; set; } = string.Empty;

    public string Estado { get; set; } = string.Empty;

    public string Prioridad { get; set; } = string.Empty;

    public string MomentoRecepcion { get; set; } = string.Empty;

    public string MomentoLlegada { get; set; } = string.Empty;

    public string Descripcion { get; set; } = string.Empty;

    public string? MomentoEventoIso { get; set; }
    public string? MomentoLlegadaIso { get; set; }
    public int TiempoRespuestaObjetivoMinutos { get; set; }
    public DateTimeOffset Ahora { get; set; }

    public int TiempoTranscurridoMinutos
    {
        get
        {
            if (!TryParseInstant(MomentoEventoIso, out DateTimeOffset inicio)) return 0;
            DateTimeOffset fin = TryParseInstant(MomentoLlegadaIso, out DateTimeOffset llegada) ? llegada : Ahora;
            return Math.Max(0, (int)Math.Floor((fin.ToUniversalTime() - inicio.ToUniversalTime()).TotalMinutes));
        }
    }

    private static bool TryParseInstant(string? value, out DateTimeOffset instant) =>
        DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out instant);

    public bool SlaIncumplido => TiempoTranscurridoMinutos > TiempoRespuestaObjetivoMinutos;
    public string SlaTexto => SlaIncumplido
        ? $"Superado por {TiempoTranscurridoMinutos - TiempoRespuestaObjetivoMinutos} min"
        : $"{Math.Max(0, TiempoRespuestaObjetivoMinutos - TiempoTranscurridoMinutos)} min restantes";
    public IBrush SlaFg => Paleta.Brocha(SlaIncumplido ? "#EF4444" : "#10B981");

    public string Codigo => $"INC-{Id}";
    public bool EsOrigenAlarma => Origen.Contains("Alarma", StringComparison.OrdinalIgnoreCase);
    public bool EsOrigenLlamada => Origen.Contains("Llamada", StringComparison.OrdinalIgnoreCase);
    public bool TieneEventoOrigen => EventoId > 0 && (EsOrigenAlarma || EsOrigenLlamada);
    public string TextoEventoOrigen => EsOrigenAlarma ? "Ver activación de alarma" : "Ver llamada de origen";

    /// <summary>Solo se puede asignar patrulla si la incidencia no está resuelta.</summary>
    public bool PuedeAsignarPatrulla => Estado is not ("Resuelta" or "Cancelada");

    public IBrush EstadoFg => Paleta.Brocha(Estado switch
    {
        "Pendiente" => "#EF4444",
        "En atención" => "#F59E0B",
        "Resuelta" => "#10B981",
        _ => "#94A3B8"
    });

    public IBrush EstadoBg => Paleta.Brocha(Estado switch
    {
        "Pendiente" => "#33EF4444",
        "En atención" => "#33F59E0B",
        "Resuelta" => "#3310B981",
        _ => "#1A94A3B8"
    });

    public IBrush EstadoBorde => Paleta.Brocha(Estado switch
    {
        "Pendiente" => "#99EF4444",
        "En atención" => "#99F59E0B",
        "Resuelta" => "#9910B981",
        _ => "#6694A3B8"
    });

    public IBrush PrioridadFg => Paleta.Brocha(Prioridad switch
    {
        "Alta" => "#EF4444",
        "Media" => "#F59E0B",
        "Baja" => "#10B981",
        _ => "#374151"
    });

    public IBrush PrioridadBg => Paleta.Brocha(Prioridad switch
    {
        "Alta" => "#33EF4444",
        "Media" => "#33F59E0B",
        "Baja" => "#3310B981",
        _ => "#1A94A3B8"
    });

    public IBrush PrioridadBorde => Paleta.Brocha(Prioridad switch
    {
        "Alta" => "#99EF4444",
        "Media" => "#99F59E0B",
        "Baja" => "#9910B981",
        _ => "#6694A3B8"
    });
}

/// <summary>Opción de patrulla para el desplegable de asignación.</summary>
public class PatrullaOpcion
{
    public PatrullaOpcion(long id, string etiqueta)
    {
        Id = id;
        Etiqueta = etiqueta;
    }

    public long Id { get; }
    public string Etiqueta { get; }
}
