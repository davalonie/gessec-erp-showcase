using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using centralita.Core.Services;
using centralita.Modules.Cuadrante.Services;
using Avalonia.Media;
using centralita.Modules.Empleados.Services;
using centralita.Modules.Patrullas.Services;
using centralita.Modules.Patrullas.ViewModels;
using centralita.Modules.Urbanizaciones.Services;
using centralita.ViewModels;
using UrbanizacionRefDto = centralita.Core.Models.UrbanizacionReferenciaDto;

namespace centralita.Modules.Cuadrante.ViewModels;

public class CuadranteViewModel : ViewModelBase
{
    private readonly PatrullasApiService _patrullasApi;
    private readonly CuadranteApiService _cuadranteApi;
    private readonly IApplicationClock _clock;

    private static readonly (string Tipo, string Visual, string HoraInicio, string HoraFin)[] Franjas =
    {
        ("MADRUGADA", "Madrugada", "00:00:00", "06:00:00"),
        ("MANANA", "Mañana", "06:00:00", "12:00:00"),
        ("TARDE", "Tarde", "12:00:00", "18:00:00"),
        ("NOCHE", "Noche", "18:00:00", "00:00:00"),
    };

    private List<TurnoDto> _turnos = new List<TurnoDto>();
    private List<PatrullaDto> _patrullas = new List<PatrullaDto>();
    private List<EmpleadoDto> _vigilantesDisponibles = new List<EmpleadoDto>();
    private Dictionary<long, List<ContratoApiDto>> _contratosPorUrbanizacion = new();

    private string _fecha;
    private bool _estaCargando;
    private bool _esFechaPasada;
    private string _mensaje = string.Empty;
    private bool _mensajeVisible;

    // ---- Modal de asignación ----
    private bool _mostrarFormAsignar;
    private CuadranteCelda? _celdaAsignar;
    private VehiculoDto? _vehiculoSeleccionado;
    private EmpleadoDto? _jefeSeleccionado;
    private string _mensajeAsignar = string.Empty;

    public CuadranteViewModel(PatrullasApiService patrullasApi, CuadranteApiService cuadranteApi,IApplicationClock clock)
    {
        _patrullasApi = patrullasApi;
        _cuadranteApi = cuadranteApi;
        _clock = clock;
        _fecha = _clock.Today.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        Filas = new ObservableCollection<CuadranteFila>();
        VehiculosAsignar = new ObservableCollection<VehiculoDto>();
        JefesAsignar = new ObservableCollection<EmpleadoDto>();
        VigilantesAsignar = new ObservableCollection<VigilanteSeleccionable>();

        RefrescarCommand = new AsyncRelayCommand(CargarAsync);
        DiaAnteriorCommand = new AsyncRelayCommand(() => CambiarDiaAsync(-1));
        DiaSiguienteCommand = new AsyncRelayCommand(() => CambiarDiaAsync(1));
        HoyCommand = new AsyncRelayCommand(IrAHoyAsync);
        CancelarAsignarCommand = new RelayCommand(() => MostrarFormAsignar = false);
        GuardarAsignarCommand = new AsyncRelayCommand(GuardarAsignarAsync);
    }

    private async Task CambiarDiaAsync(int dias)
    {
        DateTime baseFecha = ParsearFecha(Fecha);
        Fecha = baseFecha.AddDays(dias).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        await CargarAsync();
    }

    private async Task IrAHoyAsync()
    {
        Fecha = _clock.Today.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        await CargarAsync();
    }

    private DateTime ParsearFecha(string texto)
    {
        if (DateTime.TryParseExact(texto?.Trim(), "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime f))
        {
            return f;
        }

        return DateTime.TryParse(texto?.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime g) ? g : _clock.Today;
    }

    public ObservableCollection<CuadranteFila> Filas { get; }
    public ObservableCollection<VehiculoDto> VehiculosAsignar { get; }
    public ObservableCollection<EmpleadoDto> JefesAsignar { get; }
    public ObservableCollection<VigilanteSeleccionable> VigilantesAsignar { get; }

    public ICommand RefrescarCommand { get; }
    public ICommand DiaAnteriorCommand { get; }
    public ICommand DiaSiguienteCommand { get; }
    public ICommand HoyCommand { get; }
    public ICommand CancelarAsignarCommand { get; }
    public ICommand GuardarAsignarCommand { get; }

    public string Fecha
    {
        get => _fecha;
        set
        {
            if (SetProperty(ref _fecha, value))
            {
                OnPropertyChanged(nameof(FechaSeleccionada));
            }
        }
    }

    public DateTime? FechaSeleccionada
    {
        get => ParsearFecha(Fecha);
        set
        {
            if (value.HasValue)
            {
                Fecha = value.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            }
        }
    }

    public bool EstaCargando { get => _estaCargando; set => SetProperty(ref _estaCargando, value); }

    public string Mensaje
    {
        get => _mensaje;
        set { if (SetProperty(ref _mensaje, value)) MensajeVisible = !string.IsNullOrWhiteSpace(value); }
    }
    public bool MensajeVisible { get => _mensajeVisible; set => SetProperty(ref _mensajeVisible, value); }

    public string TextoResumen => $"Cuadrante del {Fecha} · {Filas.Count} urbanizaciones";

    /// <summary>La fecha del cuadrante es anterior a hoy → solo lectura.</summary>
    public bool EsFechaPasada
    {
        get => _esFechaPasada;
        set => SetProperty(ref _esFechaPasada, value);
    }

    // ---- Modal ----
    public bool MostrarFormAsignar { get => _mostrarFormAsignar; set => SetProperty(ref _mostrarFormAsignar, value); }
    public VehiculoDto? VehiculoSeleccionado { get => _vehiculoSeleccionado; set => SetProperty(ref _vehiculoSeleccionado, value); }
    public EmpleadoDto? JefeSeleccionado
    {
        get => _jefeSeleccionado;
        set
        {
            if (SetProperty(ref _jefeSeleccionado, value))
            {
                RebuildVigilantesAsignar();
            }
        }
    }
    public string MensajeAsignar
    {
        get => _mensajeAsignar;
        set { if (SetProperty(ref _mensajeAsignar, value)) OnPropertyChanged(nameof(MensajeAsignarVisible)); }
    }
    public bool MensajeAsignarVisible => !string.IsNullOrWhiteSpace(_mensajeAsignar);

    public string TituloAsignar =>
        _celdaAsignar == null ? "Asignar patrulla" : $"Asignar patrulla · {_celdaAsignar.UrbanizacionNombre} · {_celdaAsignar.FranjaVisual} · {_celdaAsignar.Fecha}";

    public async Task CargarAsync()
    {
        try
        {
            EstaCargando = true;
            Mensaje = string.Empty;

            string fechaIso = ANiso(Fecha) ?? _clock.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            CuadranteResponse datos = await _cuadranteApi.ObtenerAsync(fechaIso);
            List<UrbanizacionRefDto> urbanizaciones = datos.Urbanizaciones;
            List<PatrullaDto> patrullas = datos.Patrullas;
            _patrullas = patrullas;
            _turnos = patrullas.Where(p => p.Turno != null).Select(p => p.Turno!).ToList();

            Filas.Clear();

            // No se puede asignar/modificar el cuadrante en días anteriores a hoy.
            bool editable = ParsearFecha(Fecha).Date >= _clock.Today;
            EsFechaPasada = !editable;

            foreach (UrbanizacionRefDto urb in urbanizaciones)
            {
                int minSemanal = 0;
                int objetivoDia = 0;

                CuadranteFila fila = new CuadranteFila(urb.Nombre, minSemanal, objetivoDia);

                int totalHoy = 0;

                foreach ((string tipo, string visual, _, _) in Franjas)
                {
                    List<string> asignadas = PatrullasEn(patrullas, urb.Id, fechaIso, tipo);
                    totalHoy += asignadas.Count;

                    CuadranteCelda celda = new CuadranteCelda(
                        urb.Id, urb.Nombre, tipo, visual, Fecha, asignadas, editable, AbrirAsignar);

                    fila.Celdas.Add(celda);
                }

                fila.EstablecerTotalHoy(totalHoy);
                Filas.Add(fila);
            }

            OnPropertyChanged(nameof(TextoResumen));
        }
        catch (Exception ex)
        {
            Filas.Clear();
            Mensaje = $"No se pudo cargar el cuadrante: {ex.Message}";
        }
        finally
        {
            EstaCargando = false;
        }
    }

    private static List<string> PatrullasEn(List<PatrullaDto> patrullas, long urbanizacionId, string fechaIso, string tipoTurno)
    {
        List<string> resultado = new List<string>();

        foreach (PatrullaDto p in patrullas)
        {
            if (p.Urbanizacion?.Id != urbanizacionId)
            {
                continue;
            }

            if (p.Turno == null)
            {
                continue;
            }

            bool mismaFecha = !string.IsNullOrWhiteSpace(p.Turno.FechaInicio)
                && p.Turno.FechaInicio.StartsWith(fechaIso, StringComparison.Ordinal);
            bool mismaFranja = string.Equals(p.Turno.TipoDeTurno, tipoTurno, StringComparison.OrdinalIgnoreCase);

            if (mismaFecha && mismaFranja)
            {
                string jefe = p.VigilanteJefe != null
                    ? $"{p.VigilanteJefe.Nombre} {p.VigilanteJefe.Apellidos}".Trim()
                    : "Sin jefe";
                int extras = p.Vigilantes?.Count ?? 0;
                resultado.Add(extras > 0 ? $"{jefe} (+{extras})" : jefe);
            }
        }

        return resultado;
    }

    // ---- Asignación ----

    private void AbrirAsignar(CuadranteCelda celda) => _ = AbrirAsignarAsync(celda);

    private async Task AbrirAsignarAsync(CuadranteCelda celda)
    {
        if (!celda.EsEditable)
        {
            Mensaje = "No se puede asignar en un día anterior a hoy.";
            return;
        }

        _celdaAsignar = celda;
        MensajeAsignar = string.Empty;
        VehiculoSeleccionado = null;
        JefeSeleccionado = null;

        OnPropertyChanged(nameof(TituloAsignar));
        MostrarFormAsignar = true;

        try
        {
            List<VehiculoDto> vehiculos = await _patrullasApi.GetVehiculosAsync();
            List<EmpleadoDto> empleados = await _patrullasApi.GetEmpleadosAsync();
            List<EmpleadoDto> vigilantes = FiltrarVigilantes(empleados);

            // Ese día: vigilantes y vehículos ya ocupados en otra patrulla.
            string? fechaIso = ANiso(celda.Fecha);
            HashSet<long> ocupados = EmpleadosOcupadosEnDia(fechaIso);
            HashSet<long> vehiculosOcupados = VehiculosOcupadosEnDia(fechaIso);

            // Vehículos disponibles (ocultamos los ya asignados ese día).
            VehiculosAsignar.Clear();
            foreach (VehiculoDto v in vehiculos)
            {
                if (!vehiculosOcupados.Contains(v.Id))
                {
                    VehiculosAsignar.Add(v);
                }
            }

            // Vigilantes disponibles ese día → sirven de jefes; los checkbox se
            // construyen aparte excluyendo al jefe seleccionado.
            _vigilantesDisponibles = new List<EmpleadoDto>();
            JefesAsignar.Clear();
            foreach (EmpleadoDto e in vigilantes)
            {
                if (ocupados.Contains(e.Id))
                {
                    continue;
                }

                _vigilantesDisponibles.Add(e);
                JefesAsignar.Add(e);
            }

            if (VehiculosAsignar.Count > 0) VehiculoSeleccionado = VehiculosAsignar[0];
            JefeSeleccionado = JefesAsignar.Count > 0 ? JefesAsignar[0] : null;   // dispara RebuildVigilantesAsignar
            RebuildVigilantesAsignar();
        }
        catch (Exception ex)
        {
            MensajeAsignar = $"No se pudieron cargar los datos: {ex.Message}";
        }
    }

    private static List<EmpleadoDto> FiltrarVigilantes(List<EmpleadoDto> empleados)
    {
        List<EmpleadoDto> soloVigilantes = new List<EmpleadoDto>();
        foreach (EmpleadoDto e in empleados)
        {
            if (string.Equals(e.TipoEmpleado, "VIGILANTE", StringComparison.OrdinalIgnoreCase))
            {
                soloVigilantes.Add(e);
            }
        }

        return soloVigilantes.Count > 0 ? soloVigilantes : empleados;
    }

    private HashSet<long> EmpleadosOcupadosEnDia(string? diaIso)
    {
        HashSet<long> ocupados = new HashSet<long>();

        if (string.IsNullOrWhiteSpace(diaIso))
        {
            return ocupados;
        }

        string dia = Diez(diaIso);

        foreach (PatrullaDto p in _patrullas)
        {
            if (p.Turno?.FechaInicio == null || Diez(p.Turno.FechaInicio) != dia)
            {
                continue;
            }

            if (p.VigilanteJefe != null)
            {
                ocupados.Add(p.VigilanteJefe.Id);
            }

            if (p.Vigilantes != null)
            {
                foreach (EmpleadoDto v in p.Vigilantes)
                {
                    if (v != null)
                    {
                        ocupados.Add(v.Id);
                    }
                }
            }
        }

        return ocupados;
    }

    private HashSet<long> VehiculosOcupadosEnDia(string? diaIso)
    {
        HashSet<long> ocupados = new HashSet<long>();

        if (string.IsNullOrWhiteSpace(diaIso))
        {
            return ocupados;
        }

        string dia = Diez(diaIso);

        foreach (PatrullaDto p in _patrullas)
        {
            if (p.Turno?.FechaInicio == null || Diez(p.Turno.FechaInicio) != dia)
            {
                continue;
            }

            if (p.Vehiculo != null)
            {
                ocupados.Add(p.Vehiculo.Id);
            }
        }

        return ocupados;
    }

    /// <summary>Reconstruye los checkbox de vigilantes excluyendo al jefe seleccionado (preservando marcas).</summary>
    private void RebuildVigilantesAsignar()
    {
        long? jefeId = JefeSeleccionado?.Id;

        HashSet<long> marcados = new HashSet<long>();
        foreach (VigilanteSeleccionable v in VigilantesAsignar)
        {
            if (v.Seleccionado)
            {
                marcados.Add(v.Empleado.Id);
            }
        }

        VigilantesAsignar.Clear();
        foreach (EmpleadoDto e in _vigilantesDisponibles)
        {
            if (jefeId != null && e.Id == jefeId)
            {
                continue;   // el jefe no aparece en "resto de vigilantes"
            }

            VigilantesAsignar.Add(new VigilanteSeleccionable(e) { Seleccionado = marcados.Contains(e.Id) });
        }
    }

    private static string Diez(string iso) => iso.Length >= 10 ? iso.Substring(0, 10) : iso;

    private async Task GuardarAsignarAsync()
    {
        CuadranteCelda? celda = _celdaAsignar;
        if (celda == null)
        {
            return;
        }

        if (VehiculoSeleccionado == null)
        {
            MensajeAsignar = "Seleccione un vehículo.";
            return;
        }

        if (JefeSeleccionado == null)
        {
            MensajeAsignar = "Seleccione el vigilante jefe.";
            return;
        }

        string? fechaIso = ANiso(celda.Fecha);
        if (fechaIso == null)
        {
            MensajeAsignar = "La fecha del cuadrante no es válida.";
            return;
        }

        try
        {
            List<long> vigilanteIds = new List<long>();
            foreach (VigilanteSeleccionable v in VigilantesAsignar)
            {
                if (v.Seleccionado && v.Empleado.Id != JefeSeleccionado.Id)
                {
                    vigilanteIds.Add(v.Empleado.Id);
                }
            }

            await _patrullasApi.CrearPatrullaConTurnoAsync(new Centralita.Shared.Patrullas.PatrullaWithShiftCreateRequest
            {
                FechaInicio = fechaIso,
                TipoDeTurno = celda.TipoTurno,
                UrbanizacionId = celda.UrbanizacionId,
                VehiculoId = VehiculoSeleccionado.Id,
                VigilanteJefeId = JefeSeleccionado.Id,
                VigilanteIds = vigilanteIds
            });

            MostrarFormAsignar = false;
            await CargarAsync();
            Mensaje = $"Patrulla asignada a {celda.UrbanizacionNombre} ({celda.FranjaVisual}).";
        }
        catch (Exception ex)
        {
            MensajeAsignar = ex.Message;
        }
    }

    /// <summary>El contrato está activo en la fecha del cuadrante si esa fecha está dentro de [inicio, fin].</summary>
    private static bool EsActivoEnFecha(string? inicioIso, string? finIso, string fechaIso) =>
        DateTime.TryParse(fechaIso, out DateTime fecha)
        && DateTime.TryParse(inicioIso, out DateTime inicio)
        && DateTime.TryParse(finIso, out DateTime fin)
        && inicio.Date <= fecha.Date
        && fin.Date >= fecha.Date;

    private static string? ANiso(string texto)
    {
        if (DateTime.TryParseExact(texto?.Trim(), "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime f))
        {
            return f.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        if (DateTime.TryParse(texto?.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime iso))
        {
            return iso.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        return null;
    }
}

public class CuadranteFila
{
    public CuadranteFila(string urbanizacionNombre, int minSemanal, int objetivoDia)
    {
        UrbanizacionNombre = urbanizacionNombre;
        MinSemanal = minSemanal;
        ObjetivoDia = objetivoDia;
        Celdas = new ObservableCollection<CuadranteCelda>();
    }

    public string UrbanizacionNombre { get; }
    public int MinSemanal { get; }
    public int ObjetivoDia { get; }
    public int TotalHoy { get; private set; }

    public ObservableCollection<CuadranteCelda> Celdas { get; }

    public string MinSemanalTexto => MinSemanal > 0 ? $"mín. {MinSemanal}/sem" : "sin contrato";
    public string ResumenDiaTexto => ObjetivoDia > 0 ? $"{TotalHoy}/{ObjetivoDia} hoy" : $"{TotalHoy} hoy";

    public void EstablecerTotalHoy(int total) => TotalHoy = total;

    public IBrush ResumenFg => Paleta.Brocha(
        ObjetivoDia == 0 ? "#94A3B8" : (TotalHoy >= ObjetivoDia ? "#10B981" : (TotalHoy > 0 ? "#F59E0B" : "#EF4444")));
}

public class CuadranteCelda
{
    private readonly Action<CuadranteCelda> _asignar;

    public CuadranteCelda(long urbanizacionId, string urbanizacionNombre, string tipoTurno, string franjaVisual,
        string fecha, List<string> patrullas, bool editable, Action<CuadranteCelda> asignar)
    {
        UrbanizacionId = urbanizacionId;
        UrbanizacionNombre = urbanizacionNombre;
        TipoTurno = tipoTurno;
        FranjaVisual = franjaVisual;
        Fecha = fecha;
        EsEditable = editable;
        Patrullas = new ObservableCollection<string>(patrullas);
        _asignar = asignar;

        AsignarCommand = new RelayCommand(() => _asignar(this));
    }

    public long UrbanizacionId { get; }
    public string UrbanizacionNombre { get; }
    public string TipoTurno { get; }
    public string FranjaVisual { get; }
    public string Fecha { get; }
    public bool EsEditable { get; }
    public ObservableCollection<string> Patrullas { get; }

    public int Count => Patrullas.Count;
    public string CountTexto => Count switch
    {
        0 => "Libre",
        1 => "1 patrulla",
        _ => $"{Count} patrullas"
    };
    public bool TienePatrullas => Count > 0;

    public ICommand AsignarCommand { get; }

    public IBrush Fg => Paleta.Brocha(TienePatrullas ? "#10B981" : "#94A3B8");
}
