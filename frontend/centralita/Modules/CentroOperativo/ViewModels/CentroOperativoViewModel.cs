using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Media;
using Avalonia.Threading;
using centralita.Core.Services;
using centralita.Models;
using centralita.Modules.Activaciones.Services;
using centralita.Modules.Incidencias.Services;
using centralita.Modules.Patrullas.Services;
using centralita.Modules.CentroOperativo.Services;
using centralita.Services;
using centralita.ViewModels;

namespace centralita.Modules.CentroOperativo.ViewModels;

public class CentroOperativoViewModel : ViewModelBase, IDisposable
{
    private const double MapaAncho = 560;
    private const double MapaAlto = 300;
    private const double MapaMargen = 24;

    private readonly CentroOperativoApiService _centroApi;
    private readonly INavigationBus _navigation;
    private readonly IAlarmEventBus _alarmEvents;

    private int _incidenciasAbiertas;
    private int _alarmasActivadas;
    private int _patrullasTotal;
    private int _alarmasTotal;

    private string _telefonoIncidencia = string.Empty;
    private string _descripcionIncidencia = string.Empty;
    private string _tipoIncidencia = "SOLICITUD_ASISTENCIA";
    private string _prioridadIncidencia = "MEDIA";
    private ResidenteTelefonoDto? _residenteEncontrado;
    private bool _busquedaSinResultado;
    private bool _modoTelefonoNoRegistrado;
    private string _nombreNotificante = string.Empty;
    private UrbanizacionTelefonoDto? _urbanizacionNotificante;
    private ZonaTelefonoDto? _zonaNotificante;
    private bool _buscandoResidente;
    private string _mensaje = string.Empty;
    private bool _mensajeVisible;
    private bool _estaCargando;

    public CentroOperativoViewModel(CentroOperativoApiService centroApi, INavigationBus navigation, IAlarmEventBus alarmEvents)
    {
        _centroApi = centroApi;
        _navigation = navigation;
        _alarmEvents = alarmEvents;
        UltimosEventos = new ObservableCollection<EventoItem>();
        IncidenciasActivas = new ObservableCollection<IncidenciaActivaItem>();
        Marcadores = new ObservableCollection<MarcadorMapa>();
        PatrullasDisponibles = new ObservableCollection<PatrullaOperativaItem>();
        TiposIncidencia = new ObservableCollection<string> { "SOLICITUD_ASISTENCIA", "ACCIDENTE", "INUNDACION", "OTRO" };
        PrioridadesIncidencia = new ObservableCollection<string> { "ALTA", "MEDIA", "BAJA" };
        UrbanizacionesNotificante = new ObservableCollection<UrbanizacionTelefonoDto>();
        ZonasNotificante = new ObservableCollection<ZonaTelefonoDto>();

        RefrescarCommand = new AsyncRelayCommand(CargarAsync);
        BuscarResidenteCommand = new AsyncRelayCommand(BuscarResidenteAsync);
        ContinuarSinResidenteCommand = new AsyncRelayCommand(ContinuarSinResidenteAsync);
        RegistrarIncidenciaCommand = new AsyncRelayCommand(RegistrarIncidenciaAsync);

        _alarmEvents.ActivacionRecibida += OnActivacionRecibida;
    }

    public ObservableCollection<EventoItem> UltimosEventos { get; }
    public ObservableCollection<IncidenciaActivaItem> IncidenciasActivas { get; }
    public ObservableCollection<MarcadorMapa> Marcadores { get; }
    public ObservableCollection<PatrullaOperativaItem> PatrullasDisponibles { get; }
    public ObservableCollection<string> TiposIncidencia { get; }
    public ObservableCollection<string> PrioridadesIncidencia { get; }
    public ObservableCollection<UrbanizacionTelefonoDto> UrbanizacionesNotificante { get; }
    public ObservableCollection<ZonaTelefonoDto> ZonasNotificante { get; }

    public ICommand RefrescarCommand { get; }
    public ICommand BuscarResidenteCommand { get; }
    public ICommand ContinuarSinResidenteCommand { get; }
    public ICommand RegistrarIncidenciaCommand { get; }

    public int IncidenciasAbiertas { get => _incidenciasAbiertas; set => SetProperty(ref _incidenciasAbiertas, value); }
    public int AlarmasActivadas { get => _alarmasActivadas; set => SetProperty(ref _alarmasActivadas, value); }
    public int PatrullasTotal { get => _patrullasTotal; set => SetProperty(ref _patrullasTotal, value); }
    public int AlarmasTotal { get => _alarmasTotal; set => SetProperty(ref _alarmasTotal, value); }

    public bool EstaCargando { get => _estaCargando; set => SetProperty(ref _estaCargando, value); }

    public string TelefonoIncidencia { get => _telefonoIncidencia; set { if (SetProperty(ref _telefonoIncidencia, value)) ReiniciarIdentificacion(); } }
    public string DescripcionIncidencia { get => _descripcionIncidencia; set => SetProperty(ref _descripcionIncidencia, value); }
    public string TipoIncidencia { get => _tipoIncidencia; set => SetProperty(ref _tipoIncidencia, value); }
    public string PrioridadIncidencia { get => _prioridadIncidencia; set => SetProperty(ref _prioridadIncidencia, value); }
    public ResidenteTelefonoDto? ResidenteEncontrado { get => _residenteEncontrado; set { if (SetProperty(ref _residenteEncontrado, value)) { OnPropertyChanged(nameof(HayResidenteEncontrado)); OnPropertyChanged(nameof(PuedeRegistrarIncidencia)); } } }
    public bool HayResidenteEncontrado => ResidenteEncontrado != null;
    public bool BusquedaSinResultado { get => _busquedaSinResultado; set { if(SetProperty(ref _busquedaSinResultado,value)){OnPropertyChanged(nameof(PuedeContinuarSinResidente));OnPropertyChanged(nameof(MostrarPanelVacio));} } }
    public bool ModoTelefonoNoRegistrado { get => _modoTelefonoNoRegistrado; set { if(SetProperty(ref _modoTelefonoNoRegistrado,value)){OnPropertyChanged(nameof(PuedeContinuarSinResidente));OnPropertyChanged(nameof(MostrarPanelVacio));OnPropertyChanged(nameof(PuedeRegistrarIncidencia));} } }
    public bool PuedeContinuarSinResidente => BusquedaSinResultado && !ModoTelefonoNoRegistrado;
    public bool MostrarPanelVacio => !HayResidenteEncontrado && !ModoTelefonoNoRegistrado;
    public string NombreNotificante { get=>_nombreNotificante;set{if(SetProperty(ref _nombreNotificante,value))OnPropertyChanged(nameof(PuedeRegistrarIncidencia));} }
    public UrbanizacionTelefonoDto? UrbanizacionNotificante { get=>_urbanizacionNotificante;set{if(SetProperty(ref _urbanizacionNotificante,value)){ZonaNotificante=null;OnPropertyChanged(nameof(HayUrbanizacionNotificante));_ = CargarZonasNotificanteAsync();OnPropertyChanged(nameof(PuedeRegistrarIncidencia));} } }
    public bool HayUrbanizacionNotificante => UrbanizacionNotificante is not null;
    public ZonaTelefonoDto? ZonaNotificante { get=>_zonaNotificante;set{if(SetProperty(ref _zonaNotificante,value))OnPropertyChanged(nameof(PuedeRegistrarIncidencia));} }
    public bool PuedeRegistrarIncidencia => HayResidenteEncontrado || (ModoTelefonoNoRegistrado && !string.IsNullOrWhiteSpace(NombreNotificante) && ZonaNotificante is not null);
    public bool BuscandoResidente { get => _buscandoResidente; set => SetProperty(ref _buscandoResidente, value); }

    public string Mensaje
    {
        get => _mensaje;
        set { if (SetProperty(ref _mensaje, value)) MensajeVisible = !string.IsNullOrWhiteSpace(value); }
    }
    public bool MensajeVisible { get => _mensajeVisible; set => SetProperty(ref _mensajeVisible, value); }

    public bool HayMarcadores => Marcadores.Count > 0;
    public bool HayPatrullasDisponibles => PatrullasDisponibles.Count > 0;
    public bool HayIncidenciasActivas => IncidenciasActivas.Count > 0;

    public async Task CargarAsync()
    {
        try
        {
            EstaCargando = true;
            Mensaje = string.Empty;

            CentroOperativoResumenDto resumen = await _centroApi.ObtenerResumenAsync();

            AlarmasTotal = (int)resumen.Estadisticas.AlarmasTotal;
            PatrullasTotal = (int)resumen.Estadisticas.PatrullasDisponibles;
            AlarmasActivadas = (int)resumen.Estadisticas.ActivacionesPendientes;
            IncidenciasAbiertas = (int)resumen.Estadisticas.IncidenciasActivas;

            IncidenciasActivas.Clear();
            foreach (CentroIncidenciaDto incidencia in resumen.Incidencias)
                IncidenciasActivas.Add(new IncidenciaActivaItem(incidencia, _navigation.PedirIncidencia));
            OnPropertyChanged(nameof(HayIncidenciasActivas));

            PatrullasDisponibles.Clear();
            foreach (CentroPatrullaDto patrulla in resumen.PatrullasDisponibles)
                PatrullasDisponibles.Add(new PatrullaOperativaItem(patrulla, _navigation.PedirPatrulla));
            OnPropertyChanged(nameof(HayPatrullasDisponibles));

            UltimosEventos.Clear();
            foreach (CentroActivacionDto activacion in resumen.Activaciones)
                UltimosEventos.Add(new EventoItem(activacion, _navigation.PedirActivacion));

            ReconstruirMapa(resumen.Activaciones);
        }
        catch (Exception ex)
        {
            AppLog.Error("Carga del centro operativo", ex);
            Mensaje = $"No se pudo cargar el centro operativo: {ex.Message}";
        }
        finally
        {
            EstaCargando = false;
        }
    }

    private static int ContarActivas(List<AlarmaActivaDto> activaciones)
    {
        int total = 0;
        foreach (AlarmaActivaDto a in activaciones)
        {
            string estado = a.EstadoActivacion ?? "RECIBIDA";
            if (estado != "FALSA" && estado != "RESUELTA")
            {
                total++;
            }
        }
        return total;
    }

    private static int ContarIncidenciasAbiertas(List<IncidenciaDto> incidencias)
    {
        int total = 0;
        foreach (IncidenciaDto i in incidencias)
        {
            if (string.IsNullOrWhiteSpace(i.MomentoLlegadaLugar))
            {
                total++;
            }
        }
        return total;
    }

    private void ReconstruirMapa(List<CentroActivacionDto> activaciones)
    {
        Marcadores.Clear();

        List<CentroActivacionDto> conCoordenadas = new();
        foreach (CentroActivacionDto a in activaciones)
        {
            if (a.Latitud != null && a.Longitud != null)
            {
                conCoordenadas.Add(a);
            }
        }

        if (conCoordenadas.Count == 0)
        {
            OnPropertyChanged(nameof(HayMarcadores));
            return;
        }

        double minLat = double.MaxValue, maxLat = double.MinValue;
        double minLon = double.MaxValue, maxLon = double.MinValue;

        foreach (CentroActivacionDto a in conCoordenadas)
        {
            minLat = Math.Min(minLat, a.Latitud!.Value);
            maxLat = Math.Max(maxLat, a.Latitud!.Value);
            minLon = Math.Min(minLon, a.Longitud!.Value);
            maxLon = Math.Max(maxLon, a.Longitud!.Value);
        }

        double rangoLat = maxLat - minLat;
        double rangoLon = maxLon - minLon;

        foreach (CentroActivacionDto a in conCoordenadas)
        {
            double x = rangoLon < 1e-9
                ? MapaAncho / 2
                : MapaMargen + (a.Longitud!.Value - minLon) / rangoLon * (MapaAncho - 2 * MapaMargen);
            double y = rangoLat < 1e-9
                ? MapaAlto / 2
                : MapaMargen + (maxLat - a.Latitud!.Value) / rangoLat * (MapaAlto - 2 * MapaMargen);

            Marcadores.Add(new MarcadorMapa(x, y, a.Activa, $"Alarma #{a.Id} · {a.Tipo} · {a.Urbanizacion}"));
        }

        OnPropertyChanged(nameof(HayMarcadores));
    }

    private void ReiniciarIdentificacion()
    {
        ResidenteEncontrado = null;
        BusquedaSinResultado = false;
        ModoTelefonoNoRegistrado = false;
        NombreNotificante = string.Empty;
        UrbanizacionNotificante = null;
        ZonaNotificante = null;
        UrbanizacionesNotificante.Clear();
        ZonasNotificante.Clear();
    }

    private async Task ContinuarSinResidenteAsync()
    {
        try
        {
            UrbanizacionesNotificante.Clear();
            foreach (UrbanizacionTelefonoDto item in await _centroApi.ObtenerUrbanizacionesAsync())
                UrbanizacionesNotificante.Add(item);
            ModoTelefonoNoRegistrado = true;
            Mensaje = string.Empty;
        }
        catch (Exception ex)
        {
            AppLog.Error("Carga de ubicaciones para teléfono no registrado", ex);
            Mensaje = ex.Message;
        }
    }

    private async Task CargarZonasNotificanteAsync()
    {
        ZonasNotificante.Clear();
        if (UrbanizacionNotificante is null) return;
        try
        {
            foreach (ZonaTelefonoDto item in await _centroApi.ObtenerZonasAsync(UrbanizacionNotificante.Id))
                ZonasNotificante.Add(item);
        }
        catch (Exception ex)
        {
            AppLog.Error("Carga de ubicaciones para teléfono no registrado", ex);
            Mensaje = ex.Message;
        }
    }

    private async Task BuscarResidenteAsync()
    {
        if (!Validacion.Telefono(TelefonoIncidencia, out string error))
        {
            Mensaje = error;
            return;
        }
        BuscandoResidente = true;
        try
        {
            ResidenteEncontrado = await _centroApi.BuscarResidenteAsync(TelefonoIncidencia.Trim());
            BusquedaSinResultado = ResidenteEncontrado == null;
            ModoTelefonoNoRegistrado = false;
            Mensaje = ResidenteEncontrado == null ? "No existe ningún residente con ese teléfono." : string.Empty;
        }
        catch (Centralita.ApiClient.ApiException ex) when ((int)ex.Problem.Status == 404)
        {
            ResidenteEncontrado = null;
            BusquedaSinResultado = true;
            ModoTelefonoNoRegistrado = false;
            Mensaje = "No existe ningún residente con ese teléfono.";
        }
        catch (Exception ex)
        {
            AppLog.Error("Búsqueda de residente por teléfono", ex);
            ResidenteEncontrado = null;
            BusquedaSinResultado = false;
            Mensaje = ex.Message;
        }
        finally { BuscandoResidente = false; }
    }

    private async Task RegistrarIncidenciaAsync()
    {
        if (!PuedeRegistrarIncidencia)
        {
            Mensaje = ModoTelefonoNoRegistrado
                ? "Indique el nombre del notificante y su ubicación."
                : "Busque y confirme primero el residente por teléfono.";
            return;
        }
        try
        {
            IncidenciaTelefonoResponse? respuesta = await _centroApi.RegistrarIncidenciaAsync(new IncidenciaTelefonoRequest
            {
                Telefono = TelefonoIncidencia.Trim(),
                Tipo = TipoIncidencia,
                Prioridad = PrioridadIncidencia,
                Descripcion = string.IsNullOrWhiteSpace(DescripcionIncidencia) ? null : DescripcionIncidencia.Trim(),
                Notificante = ModoTelefonoNoRegistrado ? NombreNotificante.Trim() : null,
                ZonaId = ModoTelefonoNoRegistrado ? ZonaNotificante?.Id : null
            });
            string persona = ResidenteEncontrado?.NombreCompleto ?? NombreNotificante.Trim();
            string confirmacion = $"Incidencia #{respuesta?.IncidenciaId} registrada para {persona}.";
            DescripcionIncidencia = string.Empty;
            ReiniciarIdentificacion();
            await CargarAsync();
            Mensaje = confirmacion;
            NotificationService.Exito("Incidencia registrada", confirmacion);
        }
        catch (Exception ex)
        {
            AppLog.Error("Registro de incidencia telefónica", ex);
            Mensaje = ex.Message;
            NotificationService.Error("No se pudo registrar la incidencia", ex.Message);
        }
    }

    private void OnActivacionRecibida(AlarmaActivaDto activacion)
    {
        Dispatcher.UIThread.Post(() =>
        {
            bool estabaAbierta = false;
            for (int i = UltimosEventos.Count - 1; i >= 0; i--)
                if (UltimosEventos[i].Id == activacion.Id)
                {
                    estabaAbierta = true;
                    UltimosEventos.RemoveAt(i);
                }

            if (!EsActivacionAbierta(activacion))
            {
                if (estabaAbierta) AlarmasActivadas = Math.Max(0, AlarmasActivadas - 1);
                return;
            }

            UltimosEventos.Insert(0, new EventoItem(activacion, _navigation.PedirActivacion));
            while (UltimosEventos.Count > 20)
            {
                UltimosEventos.RemoveAt(UltimosEventos.Count - 1);
            }

            AlarmasActivadas++;
        });
    }

    private static bool EsActivacionAbierta(AlarmaActivaDto activacion) =>
        !string.Equals(activacion.EstadoActivacion, "FALSA", StringComparison.OrdinalIgnoreCase) &&
        !string.Equals(activacion.EstadoActivacion, "RESUELTA", StringComparison.OrdinalIgnoreCase);

    public void Dispose()
    {
        _alarmEvents.ActivacionRecibida -= OnActivacionRecibida;
        GC.SuppressFinalize(this);
    }
}

public class PatrullaOperativaItem
{
    public PatrullaOperativaItem(CentroPatrullaDto patrulla, Action<long> abrir)
    {
        Id = patrulla.Id;
        Identificador = $"Patrulla #{patrulla.Id}";
        Urbanizacion = patrulla.Urbanizacion;
        Vehiculo = patrulla.Matricula;
        Responsable = $"{patrulla.ResponsableNombre} {patrulla.ResponsableApellidos}".Trim();
        AbrirCommand = new RelayCommand(() => abrir(Id));
    }

    public PatrullaOperativaItem(PatrullaDto patrulla, Action<long> abrir)
    {
        Id = patrulla.Id;
        Identificador = $"Patrulla #{patrulla.Id}";
        Urbanizacion = patrulla.Urbanizacion?.Nombre ?? "Sin urbanización";
        Vehiculo = patrulla.Vehiculo?.Matricula ?? "Sin vehículo";
        Responsable = patrulla.VigilanteJefe == null
            ? "Sin responsable"
            : $"{patrulla.VigilanteJefe.Nombre} {patrulla.VigilanteJefe.Apellidos}".Trim();
        AbrirCommand = new RelayCommand(() => abrir(Id));
    }

    public long Id { get; }
    public string Identificador { get; }
    public string Urbanizacion { get; }
    public string Vehiculo { get; }
    public string Responsable { get; }
    public ICommand AbrirCommand { get; }
}

public class IncidenciaActivaItem
{
    public IncidenciaActivaItem(CentroIncidenciaDto dto, Action<long> abrir)
    {
        Id = dto.Id;
        Tipo = TipoVisual(dto.Tipo);
        Urbanizacion = dto.Urbanizacion;
        Estado = dto.PatrullaId == null ? "Pendiente" : "En atención";
        Prioridad = dto.Prioridad switch { "ALTA" => "Alta", "BAJA" => "Baja", _ => "Media" };
        AbrirCommand = new RelayCommand(() => abrir(Id));
    }

    public IncidenciaActivaItem(IncidenciaDto dto, Action<long> abrir)
    {
        Id = dto.Id;
        Tipo = TipoVisual(dto.Tipo);
        Urbanizacion = dto.Zona?.Urbanizacion?.Nombre ?? "Sin urbanización";
        Estado = dto.Patrulla == null ? "Pendiente" : "En atención";
        Prioridad = dto.Prioridad switch { "ALTA" => "Alta", "BAJA" => "Baja", _ => "Media" };
        AbrirCommand = new RelayCommand(() => abrir(Id));
    }

    private static string TipoVisual(string? tipo) => tipo switch
    {
        "ACCIDENTE" => "Accidente",
        "INUNDACION" => "Inundación",
        "SOLICITUD_ASISTENCIA" => "Solicitud de asistencia",
        "ALARMA_ACTIVA" => "Alarma activa",
        _ => tipo ?? "Incidencia"
    };

    public long Id { get; }
    public string Codigo => $"INC-{Id}";
    public string Tipo { get; }
    public string Urbanizacion { get; }
    public string Estado { get; }
    public string Prioridad { get; }
    public ICommand AbrirCommand { get; }
    public IBrush PrioridadFg => Paleta.Brocha(Prioridad switch
    {
        "Alta" => "#EF4444",
        "Baja" => "#10B981",
        _ => "#F59E0B"
    });
}

public class EventoItem
{
    private readonly long _id;
    private readonly string _titulo;
    private readonly string _momento;
    private readonly string _estado;

    public EventoItem(AlarmaActivaDto dto, Action<long> abrir)
    {
        _id = dto.Id;
        string tipo = dto.Alarma?.TipoVisual ?? "Alarma";
        string urb = dto.Alarma?.NombreUrbanizacion ?? string.Empty;
        _titulo = string.IsNullOrWhiteSpace(urb) ? $"Alarma · {tipo}" : $"{tipo} · {urb}";
        _momento = dto.MomentoVisual;
        _estado = dto.EstadoActivacionVisual;
        AbrirCommand = new RelayCommand(() => abrir(dto.Id));
    }

    public EventoItem(CentroActivacionDto dto, Action<long> abrir)
    {
        _id = dto.Id;
        _titulo = string.IsNullOrWhiteSpace(dto.Urbanizacion)
            ? $"Alarma · {dto.Tipo}" : $"{dto.Tipo} · {dto.Urbanizacion}";
        _momento = FechaHoraApp.Formatear(dto.Momento, "dd/MM/yyyy HH:mm");
        _estado = dto.Estado switch
        {
            "RECIBIDA" => "Recibida", "VERIFICANDO" => "Verificando",
            "CONFIRMADA" => "Confirmada", "EN_CURSO" => "En curso",
            _ => dto.Estado ?? "-"
        };
        AbrirCommand = new RelayCommand(() => abrir(dto.Id));
    }

    public long Id => _id;
    public ICommand AbrirCommand { get; }

    public string Titulo => _titulo;
    public string Momento => _momento;
    public string Estado => _estado;

    public IBrush EstadoFg => Paleta.Brocha(_estado switch
    {
        "Falsa alarma" => "#6B7280",
        "Resuelta" => "#047857",
        _ => "#B91C1C"
    });
}

public class MarcadorMapa
{
    public MarcadorMapa(double x, double y, bool activa, string etiqueta)
    {
        X = x;
        Y = y;
        Etiqueta = etiqueta;
        Relleno = Paleta.Brocha(activa ? "#DC2626" : "#9CA3AF");
    }

    public double X { get; }
    public double Y { get; }
    public string Etiqueta { get; }
    public IBrush Relleno { get; }
}
