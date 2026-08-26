using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using centralita.Core.Models;
using centralita.Modules.Empleados.Services;
using centralita.Modules.Patrullas.Services;
using centralita.ViewModels;
using Centralita.Shared.Patrullas;

namespace centralita.Modules.Patrullas.ViewModels;

// Mismo flujo que la web: el usuario define el turno y la disponibilidad se
// consulta para el intervalo antes de crear turno y patrulla atómicamente.
public partial class PatrullasViewModel
{
    private bool _mostrarFormularioNuevaPatrulla;
    private UrbanizacionReferenciaDto? _urbanizacionNuevaSeleccionada;
    private VehiculoDto? _vehiculoNuevaSeleccionado;
    private EmpleadoDto? _jefeNuevaSeleccionado;
    private DateTime? _fechaTurnoNueva;
    private TimeSpan? _horaInicioNueva;
    private TimeSpan? _horaFinNueva;
    private TipoTurnoOpcion? _tipoTurnoNuevaSeleccionado;
    private string _mensajeNuevaPatrulla = string.Empty;
    private bool _mensajeNuevaPatrullaVisible;
    private string _textoDisponibilidad = string.Empty;
    private bool _actualizandoDisponibilidad;
    private int _versionDisponibilidad;
    private string _busquedaVehiculo = string.Empty;
    private string _busquedaJefe = string.Empty;
    private string _busquedaVigilante = string.Empty;
    private bool _selectorVehiculoAbierto;
    private bool _selectorJefeAbierto;
    private bool _selectorVigilanteAbierto;
    private List<EmpleadoDto> _vigilantesTodos = [];
    private List<VehiculoDto> _vehiculosTodos = [];
    private List<EmpleadoDto> _vigilantesDisponibles = [];

    public ObservableCollection<UrbanizacionReferenciaDto> UrbanizacionesNueva { get; } = [];
    public ObservableCollection<VehiculoDto> VehiculosNueva { get; } = [];
    public ObservableCollection<EmpleadoDto> EmpleadosJefe { get; } = [];
    public ObservableCollection<VigilanteSeleccionable> VigilantesSeleccionables { get; } = [];
    public ObservableCollection<VehiculoDto> VehiculosFiltrados { get; } = [];
    public ObservableCollection<EmpleadoDto> JefesFiltrados { get; } = [];
    public ObservableCollection<EmpleadoDto> VigilantesFiltrados { get; } = [];
    public ObservableCollection<VigilanteSeleccionadoItem> VigilantesSeleccionados { get; } = [];
    public ObservableCollection<TipoTurnoOpcion> TiposTurnoNueva { get; } =
    [new("MADRUGADA", "Madrugada"), new("MANANA", "Mañana"), new("TARDE", "Tarde"), new("NOCHE", "Noche")];

    public ICommand AbrirNuevaPatrullaCommand { get; private set; } = null!;
    public ICommand CancelarNuevaPatrullaCommand { get; private set; } = null!;
    public ICommand GuardarNuevaPatrullaCommand { get; private set; } = null!;
    public ICommand SeleccionarVehiculoCommand { get; private set; } = null!;
    public ICommand SeleccionarJefeCommand { get; private set; } = null!;
    public ICommand AnadirVigilanteCommand { get; private set; } = null!;
    public ICommand AlternarVehiculosCommand { get; private set; } = null!;
    public ICommand AlternarJefesCommand { get; private set; } = null!;
    public ICommand AlternarVigilantesCommand { get; private set; } = null!;

    private void InicializarNuevaPatrulla()
    {
        AbrirNuevaPatrullaCommand = new AsyncRelayCommand(AbrirNuevaPatrullaAsync);
        CancelarNuevaPatrullaCommand = new RelayCommand(CancelarNuevaPatrulla);
        GuardarNuevaPatrullaCommand = new AsyncRelayCommand(GuardarNuevaPatrullaAsync);
        SeleccionarVehiculoCommand = new RelayCommand<VehiculoDto>(SeleccionarVehiculo);
        SeleccionarJefeCommand = new RelayCommand<EmpleadoDto>(SeleccionarJefe);
        AnadirVigilanteCommand = new RelayCommand<EmpleadoDto>(AnadirVigilante);
        AlternarVehiculosCommand = new RelayCommand(() => SelectorVehiculoAbierto = !SelectorVehiculoAbierto);
        AlternarJefesCommand = new RelayCommand(() => SelectorJefeAbierto = !SelectorJefeAbierto);
        AlternarVigilantesCommand = new RelayCommand(() => SelectorVigilanteAbierto = !SelectorVigilanteAbierto);
    }

    public bool MostrarFormularioNuevaPatrulla { get => _mostrarFormularioNuevaPatrulla; set => SetProperty(ref _mostrarFormularioNuevaPatrulla, value); }
    public UrbanizacionReferenciaDto? UrbanizacionNuevaSeleccionada { get => _urbanizacionNuevaSeleccionada; set => SetProperty(ref _urbanizacionNuevaSeleccionada, value); }
    public VehiculoDto? VehiculoNuevaSeleccionado { get => _vehiculoNuevaSeleccionado; set => SetProperty(ref _vehiculoNuevaSeleccionado, value); }
    public EmpleadoDto? JefeNuevaSeleccionado
    {
        get => _jefeNuevaSeleccionado;
        set { if (SetProperty(ref _jefeNuevaSeleccionado, value)) RebuildVigilantesNueva(); }
    }
    public DateTime? FechaTurnoNueva
    {
        get => _fechaTurnoNueva;
        set { if (SetProperty(ref _fechaTurnoNueva, value)) _ = ActualizarDisponibilidadAsync(); }
    }
    public DateTime FechaMinimaTurno => HoyMadrid();
    public TimeSpan? HoraInicioNueva
    {
        get => _horaInicioNueva;
        set { if (SetProperty(ref _horaInicioNueva, value)) { OnPropertyChanged(nameof(HoraInicioTexto)); _ = ActualizarDisponibilidadAsync(); } }
    }
    public TimeSpan? HoraFinNueva
    {
        get => _horaFinNueva;
        set { if (SetProperty(ref _horaFinNueva, value)) { OnPropertyChanged(nameof(HoraFinTexto)); _ = ActualizarDisponibilidadAsync(); } }
    }
    public string HoraInicioTexto
    {
        get => HoraInicioNueva is null ? string.Empty : FormatearHora(HoraInicioNueva.Value);
        set { if (TimeSpan.TryParseExact(value, @"hh\:mm", null, out TimeSpan hora)) HoraInicioNueva = hora; }
    }
    public string HoraFinTexto
    {
        get => HoraFinNueva is null ? string.Empty : FormatearHora(HoraFinNueva.Value);
        set { if (TimeSpan.TryParseExact(value, @"hh\:mm", null, out TimeSpan hora)) HoraFinNueva = hora; }
    }
    public TipoTurnoOpcion? TipoTurnoNuevaSeleccionado
    {
        get => _tipoTurnoNuevaSeleccionado;
        set
        {
            if (!SetProperty(ref _tipoTurnoNuevaSeleccionado, value) || value is null) return;
            (HoraInicioNueva, HoraFinNueva) = HorasTurno(value.Valor);
        }
    }
    public string MensajeNuevaPatrulla
    {
        get => _mensajeNuevaPatrulla;
        set { if (SetProperty(ref _mensajeNuevaPatrulla, value)) MensajeNuevaPatrullaVisible = !string.IsNullOrWhiteSpace(value); }
    }
    public bool MensajeNuevaPatrullaVisible { get => _mensajeNuevaPatrullaVisible; set => SetProperty(ref _mensajeNuevaPatrullaVisible, value); }
    public string TextoDisponibilidad { get => _textoDisponibilidad; set => SetProperty(ref _textoDisponibilidad, value); }
    public bool ActualizandoDisponibilidad { get => _actualizandoDisponibilidad; set => SetProperty(ref _actualizandoDisponibilidad, value); }
    public string BusquedaVehiculo
    {
        get => _busquedaVehiculo;
        set { if (SetProperty(ref _busquedaVehiculo, value)) { if (value != Etiqueta(VehiculoNuevaSeleccionado)) VehiculoNuevaSeleccionado = null; SelectorVehiculoAbierto = true; FiltrarVehiculos(); } }
    }
    public string BusquedaJefe
    {
        get => _busquedaJefe;
        set { if (SetProperty(ref _busquedaJefe, value)) { if (value != Etiqueta(JefeNuevaSeleccionado)) JefeNuevaSeleccionado = null; SelectorJefeAbierto = true; FiltrarJefes(); } }
    }
    public string BusquedaVigilante
    {
        get => _busquedaVigilante;
        set { if (SetProperty(ref _busquedaVigilante, value)) { SelectorVigilanteAbierto = true; FiltrarVigilantes(); } }
    }
    public bool SelectorVehiculoAbierto { get => _selectorVehiculoAbierto; set { if (SetProperty(ref _selectorVehiculoAbierto, value)) { if (value) FiltrarVehiculos(); OnPropertyChanged(nameof(ResultadosVehiculoVisibles)); } } }
    public bool SelectorJefeAbierto { get => _selectorJefeAbierto; set { if (SetProperty(ref _selectorJefeAbierto, value)) { if (value) FiltrarJefes(); OnPropertyChanged(nameof(ResultadosJefeVisibles)); } } }
    public bool SelectorVigilanteAbierto { get => _selectorVigilanteAbierto; set { if (SetProperty(ref _selectorVigilanteAbierto, value)) { if (value) FiltrarVigilantes(); OnPropertyChanged(nameof(ResultadosVigilanteVisibles)); } } }
    public bool ResultadosVehiculoVisibles => SelectorVehiculoAbierto && VehiculoNuevaSeleccionado is null;
    public bool ResultadosJefeVisibles => SelectorJefeAbierto && JefeNuevaSeleccionado is null;
    public bool ResultadosVigilanteVisibles => SelectorVigilanteAbierto;
    public bool NoHayVigilantesSeleccionados => VigilantesSeleccionados.Count == 0;

    private async Task AbrirNuevaPatrullaAsync()
    {
        LimpiarFormularioNuevaPatrulla();
        MostrarFormularioNuevaPatrulla = true;
        ActualizandoDisponibilidad = true;
        TextoDisponibilidad = "Cargando recursos disponibles…";
        try
        {
            Task<List<UrbanizacionReferenciaDto>> urbanizaciones = _api.GetUrbanizacionesAsync();
            Task<List<VehiculoDto>> vehiculos = _api.GetVehiculosAsync();
            Task<List<EmpleadoDto>> empleados = _api.GetEmpleadosAsync();
            await Task.WhenAll(urbanizaciones, vehiculos, empleados);
            UrbanizacionesNueva.Clear();
            foreach (UrbanizacionReferenciaDto item in urbanizaciones.Result) UrbanizacionesNueva.Add(item);
            _vehiculosTodos = vehiculos.Result;
            List<EmpleadoDto> vigilantes = empleados.Result.Where(e => string.Equals(e.TipoEmpleado, "VIGILANTE", StringComparison.OrdinalIgnoreCase)).ToList();
            _vigilantesTodos = vigilantes.Count > 0 ? vigilantes : empleados.Result;
            UrbanizacionNuevaSeleccionada = UrbanizacionesNueva.FirstOrDefault();
            await ActualizarDisponibilidadAsync(permitirFormularioOculto: true);
        }
        catch (Exception ex)
        {
            TextoDisponibilidad = string.Empty;
            MensajeNuevaPatrulla = $"No se pudieron cargar los datos: {ex.Message}";
        }
        finally { ActualizandoDisponibilidad = false; }
    }

    private async Task ActualizarDisponibilidadAsync(bool permitirFormularioOculto = false)
    {
        int version = ++_versionDisponibilidad;
        if ((!MostrarFormularioNuevaPatrulla && !permitirFormularioOculto)
            || FechaTurnoNueva is null || HoraInicioNueva is null || HoraFinNueva is null) return;
        ActualizandoDisponibilidad = true;
        TextoDisponibilidad = "Comprobando disponibilidad…";
        MensajeNuevaPatrulla = string.Empty;
        try
        {
            PatrullaDisponibilidadDto disponibilidad = await _api.GetDisponibilidadAsync(
                FechaTurnoNueva.Value.ToString("yyyy-MM-dd"), FormatearHora(HoraInicioNueva.Value), FormatearHora(HoraFinNueva.Value));
            if (version != _versionDisponibilidad) return;
            VehiculosNueva.Clear();
            foreach (VehiculoDto item in _vehiculosTodos.Where(v => !disponibilidad.VehiculoIdsOcupados.Contains(v.Id))) VehiculosNueva.Add(item);
            VehiculoNuevaSeleccionado = null;
            _vigilantesDisponibles = _vigilantesTodos.Where(e => !disponibilidad.EmpleadoIdsOcupados.Contains(e.Id)).ToList();
            EmpleadosJefe.Clear();
            foreach (EmpleadoDto item in _vigilantesDisponibles) EmpleadosJefe.Add(item);
            JefeNuevaSeleccionado = null;
            VigilantesSeleccionados.Clear();
            _busquedaVehiculo = _busquedaJefe = _busquedaVigilante = string.Empty;
            OnPropertyChanged(nameof(BusquedaVehiculo)); OnPropertyChanged(nameof(BusquedaJefe)); OnPropertyChanged(nameof(BusquedaVigilante));
            SelectorVehiculoAbierto = SelectorJefeAbierto = SelectorVigilanteAbierto = false;
            RebuildVigilantesNueva();
            TextoDisponibilidad = $"{VehiculosNueva.Count} vehículos y {_vigilantesDisponibles.Count} vigilantes disponibles durante este turno.";
        }
        catch (Exception ex)
        {
            if (version == _versionDisponibilidad) { TextoDisponibilidad = string.Empty; MensajeNuevaPatrulla = ex.Message; }
        }
        finally { if (version == _versionDisponibilidad) ActualizandoDisponibilidad = false; }
    }

    private void RebuildVigilantesNueva()
    {
        HashSet<long> seleccionados = VigilantesSeleccionables.Where(x => x.Seleccionado).Select(x => x.Empleado.Id).ToHashSet();
        VigilantesSeleccionables.Clear();
        foreach (EmpleadoDto item in _vigilantesDisponibles.Where(e => e.Id != JefeNuevaSeleccionado?.Id))
            VigilantesSeleccionables.Add(new VigilanteSeleccionable(item) { Seleccionado = seleccionados.Contains(item.Id) });
    }

    private void FiltrarVehiculos()
    {
        VehiculosFiltrados.Clear();
        foreach (VehiculoDto item in VehiculosNueva.Where(x => Coincide(Etiqueta(x), BusquedaVehiculo))) VehiculosFiltrados.Add(item);
        OnPropertyChanged(nameof(ResultadosVehiculoVisibles));
    }
    private void FiltrarJefes()
    {
        JefesFiltrados.Clear();
        foreach (EmpleadoDto item in EmpleadosJefe.Where(x => Coincide(Etiqueta(x), BusquedaJefe))) JefesFiltrados.Add(item);
        OnPropertyChanged(nameof(ResultadosJefeVisibles));
        FiltrarVigilantes();
    }
    private void FiltrarVigilantes()
    {
        HashSet<long> elegidos = VigilantesSeleccionados.Select(x => x.Id).ToHashSet();
        VigilantesFiltrados.Clear();
        foreach (EmpleadoDto item in _vigilantesDisponibles.Where(x => x.Id != JefeNuevaSeleccionado?.Id && !elegidos.Contains(x.Id) && Coincide(Etiqueta(x), BusquedaVigilante)))
            VigilantesFiltrados.Add(item);
        OnPropertyChanged(nameof(ResultadosVigilanteVisibles));
    }
    private void SeleccionarVehiculo(VehiculoDto? item)
    {
        if (item is null) return;
        VehiculoNuevaSeleccionado = item; _busquedaVehiculo = Etiqueta(item); OnPropertyChanged(nameof(BusquedaVehiculo));
        SelectorVehiculoAbierto = false;
        OnPropertyChanged(nameof(ResultadosVehiculoVisibles));
    }
    private void SeleccionarJefe(EmpleadoDto? item)
    {
        if (item is null) return;
        JefeNuevaSeleccionado = item; _busquedaJefe = Etiqueta(item); OnPropertyChanged(nameof(BusquedaJefe));
        SelectorJefeAbierto = false;
        OnPropertyChanged(nameof(ResultadosJefeVisibles)); FiltrarVigilantes();
    }
    private void AnadirVigilante(EmpleadoDto? item)
    {
        if (item is null || VigilantesSeleccionados.Any(x => x.Id == item.Id)) return;
        VigilantesSeleccionados.Add(new VigilanteSeleccionadoItem(item, QuitarVigilante));
        OnPropertyChanged(nameof(NoHayVigilantesSeleccionados));
        _busquedaVigilante = string.Empty; OnPropertyChanged(nameof(BusquedaVigilante)); SelectorVigilanteAbierto = false;
    }
    private void QuitarVigilante(long id)
    {
        VigilanteSeleccionadoItem? item = VigilantesSeleccionados.FirstOrDefault(x => x.Id == id);
        if (item is not null) VigilantesSeleccionados.Remove(item);
        OnPropertyChanged(nameof(NoHayVigilantesSeleccionados));
        FiltrarVigilantes();
    }
    private static bool Coincide(string etiqueta, string texto) => string.IsNullOrWhiteSpace(texto) || etiqueta.Contains(texto.Trim(), StringComparison.OrdinalIgnoreCase);
    private static string Etiqueta(VehiculoDto? item) => item is null ? string.Empty : $"{item.Matricula} · {item.Marca} {item.Modelo}".Trim();
    private static string Etiqueta(EmpleadoDto? item) => item is null ? string.Empty : $"{item.Nombre} {item.Apellidos} · {item.Nif}".Trim();

    private void CancelarNuevaPatrulla() { MostrarFormularioNuevaPatrulla = false; LimpiarFormularioNuevaPatrulla(); }

    private async Task GuardarNuevaPatrullaAsync()
    {
        if (FechaTurnoNueva is null || HoraInicioNueva is null || HoraFinNueva is null) { MensajeNuevaPatrulla = "Selecciona la fecha y el tipo de turno."; return; }
        if (FechaTurnoNueva.Value.Date + HoraInicioNueva.Value <= AhoraMadrid()) { MensajeNuevaPatrulla = "El turno debe comenzar después de la fecha y hora actuales de Madrid."; return; }
        if (HoraFinNueva == HoraInicioNueva) { MensajeNuevaPatrulla = "La hora de fin debe ser distinta de la hora de inicio."; return; }
        if (VehiculoNuevaSeleccionado is null) { MensajeNuevaPatrulla = "Selecciona un vehículo disponible."; return; }
        if (UrbanizacionNuevaSeleccionada is null) { MensajeNuevaPatrulla = "Selecciona una urbanización."; return; }
        if (JefeNuevaSeleccionado is null) { MensajeNuevaPatrulla = "Selecciona un vigilante jefe disponible."; return; }
        if (TipoTurnoNuevaSeleccionado is null) { MensajeNuevaPatrulla = "Selecciona el tipo de turno."; return; }
        try
        {
            await _api.CrearPatrullaConTurnoAsync(new PatrullaWithShiftCreateRequest
            {
                FechaInicio = FechaTurnoNueva.Value.ToString("yyyy-MM-dd"), TipoDeTurno = TipoTurnoNuevaSeleccionado.Valor,
                VehiculoId = VehiculoNuevaSeleccionado.Id, UrbanizacionId = UrbanizacionNuevaSeleccionada.Id,
                VigilanteJefeId = JefeNuevaSeleccionado.Id,
                VigilanteIds = VigilantesSeleccionados.Select(x => x.Id).ToList()
            });
            MostrarFormularioNuevaPatrulla = false;
            LimpiarFormularioNuevaPatrulla();
            await CargarAsync();
        }
        catch (Exception ex) { MensajeNuevaPatrulla = ex.Message; }
    }

    private void LimpiarFormularioNuevaPatrulla()
    {
        _versionDisponibilidad++;
        UrbanizacionNuevaSeleccionada = null; VehiculoNuevaSeleccionado = null; JefeNuevaSeleccionado = null;
        (DateTime fecha, string tipo) = ProximoTurno(AhoraMadrid());
        FechaTurnoNueva = fecha;
        TipoTurnoNuevaSeleccionado = TiposTurnoNueva.First(x => x.Valor == tipo);
        TextoDisponibilidad = string.Empty; MensajeNuevaPatrulla = string.Empty;
        VigilantesSeleccionables.Clear(); VigilantesSeleccionados.Clear();
        OnPropertyChanged(nameof(NoHayVigilantesSeleccionados));
        _busquedaVehiculo = _busquedaJefe = _busquedaVigilante = string.Empty;
        SelectorVehiculoAbierto = SelectorJefeAbierto = SelectorVigilanteAbierto = false;
        OnPropertyChanged(nameof(BusquedaVehiculo)); OnPropertyChanged(nameof(BusquedaJefe)); OnPropertyChanged(nameof(BusquedaVigilante));
    }

    private static DateTime HoyMadrid() => AhoraMadrid().Date;
    private static DateTime AhoraMadrid() => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid"));
    private static (DateTime Fecha, string Tipo) ProximoTurno(DateTime ahora)
    {
        (string Tipo, int Hora)[] franjas =
            [("MADRUGADA", 0), ("MANANA", 6), ("TARDE", 12), ("NOCHE", 18)];
        foreach ((string tipo, int hora) in franjas)
            if (ahora.Date.AddHours(hora) > ahora)
                return (ahora.Date, tipo);
        return (ahora.Date.AddDays(1), "MADRUGADA");
    }
    private static string FormatearHora(TimeSpan hora) => $"{hora.Hours:00}:{hora.Minutes:00}";
    private static (TimeSpan Inicio, TimeSpan Fin) HorasTurno(string tipo) => tipo switch
    {
        "MADRUGADA" => (TimeSpan.Zero, TimeSpan.FromHours(6)),
        "TARDE" => (TimeSpan.FromHours(12), TimeSpan.FromHours(18)),
        "NOCHE" => (TimeSpan.FromHours(18), TimeSpan.Zero),
        _ => (TimeSpan.FromHours(6), TimeSpan.FromHours(12))
    };
}

public sealed record TipoTurnoOpcion(string Valor, string Nombre)
{
    public string Etiqueta => $"{Nombre} · {Valor switch { "MADRUGADA" => "00:00–06:00", "MANANA" => "06:00–12:00", "TARDE" => "12:00–18:00", _ => "18:00–00:00" }}";
}
public sealed class VigilanteSeleccionable
{
    public VigilanteSeleccionable(EmpleadoDto empleado) => Empleado = empleado;
    public EmpleadoDto Empleado { get; }
    public bool Seleccionado { get; set; }
    public string Nombre => $"{Empleado.Nombre} {Empleado.Apellidos} · {Empleado.Nif}".Trim();
}

public sealed class VigilanteSeleccionadoItem
{
    public VigilanteSeleccionadoItem(EmpleadoDto empleado, Action<long> quitar)
    {
        Id = empleado.Id;
        Etiqueta = $"{empleado.Nombre} {empleado.Apellidos} · {empleado.Nif}".Trim();
        QuitarCommand = new RelayCommand(() => quitar(Id));
    }
    public long Id { get; }
    public string Etiqueta { get; }
    public ICommand QuitarCommand { get; }
}
