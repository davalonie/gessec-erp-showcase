using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Media;
using centralita.Core.Services;
using centralita.Core.ViewModels;
using centralita.Modules.Empleados.Services;
using centralita.Modules.Patrullas.Services;
using centralita.ViewModels;
using centralita.Core.Auth;

namespace centralita.Modules.Patrullas.ViewModels;

public partial class PatrullasViewModel : ListadoPaginadoViewModel<PatrullaItem>
{
    private readonly PatrullasApiService _api;
    private readonly ISessionCoordinator _session;

    private PatrullaItem? _seleccionada;

    private string _turnoFiltro = "Todos";
    private string _urbanizacionFiltro = "Todas";
    private string _estadoFiltro = "Todos";
    private string _textoBusqueda = string.Empty;

    // Totales globales (toda la BD) para las tarjetas.
    private int _statTotal;
    private int _statFuturas;
    private int _statEnServicioLibre;
    private int _statEnServicioOcupado;
    private int _statCaducadas;
    private bool _actualizandoCombo;

    public PatrullasViewModel(PatrullasApiService api,ISessionCoordinator session)
    {
        _api = api;
        _session=session;
        PatrullasFiltradas = new ObservableCollection<PatrullaItem>();

        TurnosFiltro = new ObservableCollection<string> { "Todos", "Madrugada", "Mañana", "Tarde", "Noche" };
        UrbanizacionesFiltro = new ObservableCollection<string> { "Todas" };
        EstadosFiltro = new ObservableCollection<string> { "Todos", "En servicio libre", "En servicio ocupado", "Futuro", "Caducado" };

        LimpiarFiltrosCommand = new RelayCommand(LimpiarFiltros);

        PedirBorradoCommand = new RelayCommand(PedirBorrado, () => Seleccionada != null);
        CancelarBorradoCommand = new RelayCommand(() => MostrarConfirmacionBorrado = false);
        ConfirmarBorradoCommand = new AsyncRelayCommand(EliminarAsync);
        AbrirBajasCommand=new AsyncRelayCommand(AbrirBajasAsync);CerrarBajasCommand=new RelayCommand(()=>MostrarBajas=false);RegistrosBaja=[];

        InicializarNuevaPatrulla();
    }

    private bool _mostrarConfirmacionBorrado;
    private string _motivoBaja = string.Empty;
    private string _mensajeAccion = string.Empty;
    private bool _mensajeAccionVisible;
    private int _versionMensajeAccion;

    public ICommand PedirBorradoCommand { get; }
    public ICommand CancelarBorradoCommand { get; }
    public ICommand ConfirmarBorradoCommand { get; }
    public ICommand AbrirBajasCommand{get;}public ICommand CerrarBajasCommand{get;}public ObservableCollection<RegistroBajaItem> RegistrosBaja{get;}
    public bool EsAdmin=>_session.IsAdmin;private bool _mostrarBajas;public bool MostrarBajas{get=>_mostrarBajas;set=>SetProperty(ref _mostrarBajas,value);}
    private async Task AbrirBajasAsync(){if(!EsAdmin)return;MostrarBajas=true;await CargarBajasAsync();}
    private async Task CargarBajasAsync(){RegistrosBaja.Clear();foreach(PatrullaDto x in await _api.GetInactivasAsync())RegistrosBaja.Add(new(x.Id,$"Patrulla #{x.Id}",x.Vehiculo?.Matricula??"Sin vehículo",ReactivarAsync));}
    private async Task ReactivarAsync(long id){await _api.ReactivarAsync(id);await Task.WhenAll(CargarAsync(),CargarBajasAsync());}

    public bool MostrarConfirmacionBorrado { get => _mostrarConfirmacionBorrado; set => SetProperty(ref _mostrarConfirmacionBorrado, value); }
    public string TextoConfirmacionBorrado => Seleccionada == null
        ? "El registro conservará su historial."
        : $"La patrulla #{Seleccionada.Id} dejará de estar operativa y conservará su historial.";
    public string MotivoBaja { get => _motivoBaja; set => SetProperty(ref _motivoBaja, value); }

    private void PedirBorrado()
    {
        MotivoBaja = string.Empty;
        MostrarConfirmacionBorrado = true;
    }

    public string MensajeAccion
    {
        get => _mensajeAccion;
        set
        {
            if (!SetProperty(ref _mensajeAccion, value)) return;
            int version = ++_versionMensajeAccion;
            MensajeAccionVisible = !string.IsNullOrWhiteSpace(value);
            if (MensajeAccionVisible) _ = OcultarMensajeAccionAsync(version);
        }
    }
    public bool MensajeAccionVisible { get => _mensajeAccionVisible; set => SetProperty(ref _mensajeAccionVisible, value); }

    private async Task OcultarMensajeAccionAsync(int version)
    {
        await Task.Delay(TimeSpan.FromSeconds(10));
        if (version == _versionMensajeAccion) MensajeAccion = string.Empty;
    }

    private async Task EliminarAsync()
    {
        if (Seleccionada == null)
        {
            return;
        }

        try
        {
            if (string.IsNullOrWhiteSpace(MotivoBaja)) { MensajeAccion = "Indica el motivo de la baja."; return; }
            await _api.DarDeBajaPatrullaAsync(Seleccionada.Id, MotivoBaja.Trim());
            MostrarConfirmacionBorrado = false;
            MensajeAccion = "Patrulla dada de baja.";
            await CargarAsync();
        }
        catch (Exception ex)
        {
            MostrarConfirmacionBorrado = false;
            MensajeAccion = ex.Message;
        }
    }

    public ObservableCollection<PatrullaItem> PatrullasFiltradas { get; }

    public ObservableCollection<string> TurnosFiltro { get; }

    public ObservableCollection<string> UrbanizacionesFiltro { get; }

    public ObservableCollection<string> EstadosFiltro { get; }

    public ICommand LimpiarFiltrosCommand { get; }

    public PatrullaItem? Seleccionada
    {
        get => _seleccionada;
        set
        {
            if (SetProperty(ref _seleccionada, value))
            {
                OnPropertyChanged(nameof(HaySeleccion));
                OnPropertyChanged(nameof(TextoConfirmacionBorrado));
                MostrarConfirmacionBorrado = false;
                (PedirBorradoCommand as RelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public bool HaySeleccion => Seleccionada != null;

    public string TurnoFiltro
    {
        get => _turnoFiltro;
        set { if (SetProperty(ref _turnoFiltro, value)) AplicarFiltros(); }
    }

    public string UrbanizacionFiltro
    {
        get => _urbanizacionFiltro;
        set { if (SetProperty(ref _urbanizacionFiltro, value) && !_actualizandoCombo) AplicarFiltros(); }
    }

    public string EstadoFiltro
    {
        get => _estadoFiltro;
        set { if (SetProperty(ref _estadoFiltro, value)) AplicarFiltros(); }
    }

    public string TextoBusqueda
    {
        get => _textoBusqueda;
        set { if (SetProperty(ref _textoBusqueda, value)) DispararBusquedaConRetardo(); }
    }

    protected override Task RecargarAsync() => CargarAsync();

    public int TotalPatrullas => _statTotal;

    public int TotalFuturas => _statFuturas;

    public int TotalEnServicioLibre => _statEnServicioLibre;

    public int TotalEnServicioOcupado => _statEnServicioOcupado;

    public int TotalCaducadas => _statCaducadas;

    /// <summary>Suma de libres + ocupadas (patrullas activas ahora).</summary>
    public int TotalEnServicio => _statEnServicioLibre + _statEnServicioOcupado;

    public int KmHoy
    {
        get
        {
            int total = 0;
            foreach (PatrullaItem p in PatrullasFiltradas)
            {
                int recorrido = p.KmFin - p.KmInicio;
                if (recorrido > 0)
                {
                    total += recorrido;
                }
            }
            return total;
        }
    }

    public string TextoMostrando =>
        _totalPaginas > 1
            ? $"Página {_paginaActual + 1} de {_totalPaginas} · {_totalElementos} patrullas"
            : $"{PatrullasFiltradas.Count} patrullas";

    private int Contar(string estado)
    {
        int total = 0;
        foreach (PatrullaItem p in PatrullasFiltradas)
        {
            if (p.Estado == estado)
            {
                total++;
            }
        }
        return total;
    }

    public async Task CargarAsync()
    {
        int? seleccionAnterior = Seleccionada?.Id;
        try
        {
            string? busqueda = string.IsNullOrWhiteSpace(TextoBusqueda) ? null : TextoBusqueda.Trim();
            string? turno = TurnoFiltro == "Todos" ? null : TurnoFiltro;
            string? urb = UrbanizacionFiltro == "Todas" ? null : UrbanizacionFiltro;
            string? estado = EstadoFiltro == "Todos" ? null : EstadoFiltro;

            // Filtros y paginación en servidor; estadísticas embebidas.
            PatrullaListadoRespuesta r =
                await _api.GetListadoAsync(_paginaActual, TamanoPagina, busqueda, turno, urb, estado);

            if (r.Content.Count == 0 && _paginaActual > 0) { _paginaActual--; await CargarAsync(); return; }

            _totalPaginas = r.TotalPages;
            _totalElementos = r.TotalElements;
            _statTotal = (int)r.Estadisticas.Total;
            _statFuturas = (int)r.Estadisticas.Futuras;
            _statEnServicioLibre = (int)r.Estadisticas.EnServicioLibre;
            _statEnServicioOcupado = (int)r.Estadisticas.EnServicioOcupado;
            _statCaducadas = (int)r.Estadisticas.Caducadas;

            PatrullasFiltradas.Clear();
            foreach (PatrullaDto dto in r.Content)
            {
                PatrullasFiltradas.Add(MapearItem(dto));
            }

            ActualizarUrbanizacionesFiltro(r.OpcionesFiltro);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            AppLog.Error("Carga de patrullas", ex);
            NotificationService.Error("No se pudieron cargar las patrullas", ex.Message);
            PatrullasFiltradas.Clear();
            _totalPaginas = 0;
            _totalElementos = 0;
            _statTotal = _statFuturas = _statEnServicioLibre = _statEnServicioOcupado = _statCaducadas = 0;
        }

        PatrullaItem? preservada = null;
        foreach (PatrullaItem item in PatrullasFiltradas) if (item.Id == seleccionAnterior) { preservada = item; break; }
        Seleccionada = preservada ?? (PatrullasFiltradas.Count > 0 ? PatrullasFiltradas[0] : null);
        RefrescarTotales();
    }

    public async Task AbrirPorIdAsync(long patrullaId)
    {
        TextoBusqueda = patrullaId.ToString();
        TurnoFiltro = "Todos";
        UrbanizacionFiltro = "Todas";
        EstadoFiltro = "Todos";
        _paginaActual = 0;
        await CargarAsync();

        foreach (PatrullaItem item in PatrullasFiltradas)
        {
            if (item.Id == patrullaId)
            {
                Seleccionada = item;
                return;
            }
        }
    }

    private static PatrullaItem MapearItem(PatrullaDto dto)
    {
        VehiculoDto? v = dto.Vehiculo;
        TurnoDto? t = dto.Turno;
        EmpleadoDto? jefe = dto.VigilanteJefe;
        int extras = dto.Vigilantes?.Count ?? 0;

        // Componentes de la patrulla (jefe + vigilantes) para el detalle.
        var componentes = new List<MiembroPatrulla>();
        if (jefe != null)
            componentes.Add(new MiembroPatrulla { Nombre = $"{jefe.Nombre} {jefe.Apellidos}".Trim(), Rol = "Jefe" });
        if (dto.Vigilantes != null)
            foreach (EmpleadoDto vig in dto.Vigilantes)
                componentes.Add(new MiembroPatrulla { Nombre = $"{vig.Nombre} {vig.Apellidos}".Trim(), Rol = "Vigilante" });

        return new PatrullaItem
        {
            Id = (int)dto.Id,
            Vigilante = jefe != null
                ? ($"{jefe.Nombre} {jefe.Apellidos}".Trim() + (extras > 0 ? $" (+{extras})" : string.Empty))
                : "Sin asignar",
            Vehiculo = v != null ? v.Matricula : "-",
            MarcaModelo = v != null ? $"{v.Marca} {v.Modelo}".Trim() : "-",
            Turno = MapearTurno(t?.TipoDeTurno),
            FranjaHoraria = Franja(t),
            Urbanizacion = string.IsNullOrWhiteSpace(dto.Urbanizacion?.Nombre) ? "-" : dto.Urbanizacion!.Nombre,
            Fecha = FormatearFecha(t?.FechaInicio),
            KmInicio = 0,
            KmFin = 0,
            Ubicacion = Ubicacion(dto),
            // El backend no modela el estado operativo de la patrulla; heurística por asignación.
            Estado = string.IsNullOrWhiteSpace(dto.Estado) ? "Caducado" : dto.Estado,
            IncidenciaActual = "-",
            Componentes = componentes
        };
    }

    private static string MapearTurno(string? tipo) => tipo switch
    {
        "MADRUGADA" => "Madrugada",
        "MANANA" => "Mañana",
        "TARDE" => "Tarde",
        "NOCHE" => "Noche",
        _ => "-"
    };

    private static string Franja(TurnoDto? t)
    {
        if (t == null || string.IsNullOrWhiteSpace(t.HoraInicio) || string.IsNullOrWhiteSpace(t.HoraFin))
        {
            return "-";
        }

        return $"{Hhmm(t.HoraInicio)} - {Hhmm(t.HoraFin)}";
    }

    private static string Hhmm(string? hora) =>
        !string.IsNullOrWhiteSpace(hora) && hora.Length >= 5 ? hora.Substring(0, 5) : (hora ?? "-");

    private static string FormatearFecha(string? iso) =>
        !string.IsNullOrWhiteSpace(iso) && DateTime.TryParse(iso, out DateTime f) ? f.ToString("dd/MM/yyyy") : "-";

    private static string Ubicacion(PatrullaDto dto) =>
        dto.Latitud != null && dto.Longitud != null
            ? $"{dto.Latitud:0.000000}, {dto.Longitud:0.000000}"
            : "-";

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
        _turnoFiltro = "Todos";
        OnPropertyChanged(nameof(TurnoFiltro));
        _urbanizacionFiltro = "Todas";
        OnPropertyChanged(nameof(UrbanizacionFiltro));
        _estadoFiltro = "Todos";
        OnPropertyChanged(nameof(EstadoFiltro));
        _textoBusqueda = string.Empty;
        OnPropertyChanged(nameof(TextoBusqueda));
        _ = CargarAsync();
    }

    private void RefrescarTotales()
    {
        OnPropertyChanged(nameof(TotalPatrullas));
        OnPropertyChanged(nameof(TotalFuturas));
        OnPropertyChanged(nameof(TotalEnServicioLibre));
        OnPropertyChanged(nameof(TotalEnServicioOcupado));
        OnPropertyChanged(nameof(TotalEnServicio));
        OnPropertyChanged(nameof(TotalCaducadas));
        OnPropertyChanged(nameof(KmHoy));
        OnPropertyChanged(nameof(TextoMostrando));
        RefrescarPaginacion();
    }
}

public class PatrullaItem
{
    public int Id { get; set; }

    public string Vigilante { get; set; } = string.Empty;

    public string Vehiculo { get; set; } = string.Empty;

    public string MarcaModelo { get; set; } = string.Empty;

    public string Turno { get; set; } = string.Empty;

    public string FranjaHoraria { get; set; } = string.Empty;

    public string Urbanizacion { get; set; } = string.Empty;

    public string Fecha { get; set; } = string.Empty;

    public int KmInicio { get; set; }

    public int KmFin { get; set; }

    public string Ubicacion { get; set; } = string.Empty;

    public string Estado { get; set; } = string.Empty;

    public string IncidenciaActual { get; set; } = string.Empty;

    public List<MiembroPatrulla> Componentes { get; set; } = new();

    public bool TieneComponentes => Componentes.Count > 0;

    public int NumComponentes => Componentes.Count;

    public string Codigo => $"P-{Id:00}";

    public string TurnoVisual => $"{Turno} ({FranjaHoraria})";

    public string KmInicioVisual => KmInicio > 0 ? $"{KmInicio:N0} km" : "-";

    public string KmFinVisual => KmFin > 0 ? $"{KmFin:N0} km" : "-";

    public string KmRecorridoVisual
    {
        get
        {
            int recorrido = KmFin - KmInicio;
            return recorrido > 0 ? $"{recorrido:N0} km" : "-";
        }
    }

    public IBrush EstadoFg => Paleta.Brocha(Estado switch
    {
        "En servicio libre"   => "#10B981",
        "En servicio ocupado" => "#F59E0B",
        "Futuro"              => "#60A5FA",
        "Caducado"            => "#EF4444",
        _ => "#94A3B8"
    });

    public IBrush EstadoBg => Paleta.Brocha(Estado switch
    {
        "En servicio libre"   => "#3310B981",
        "En servicio ocupado" => "#33F59E0B",
        "Futuro"              => "#3360A5FA",
        "Caducado"            => "#33EF4444",
        _ => "#1A94A3B8"
    });

    public IBrush EstadoBorde => Paleta.Brocha(Estado switch
    {
        "En servicio libre"   => "#9910B981",
        "En servicio ocupado" => "#99F59E0B",
        "Futuro"              => "#9960A5FA",
        "Caducado"            => "#99EF4444",
        _ => "#6694A3B8"
    });
}

/// <summary>Un componente de la patrulla (jefe o vigilante) para el detalle.</summary>
public class MiembroPatrulla
{
    public string Nombre { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;

    public bool EsJefe => Rol == "Jefe";

    public IBrush RolFg => Paleta.Brocha(EsJefe ? "#A78BFA" : "#F59E0B");
    public IBrush RolBg => Paleta.Brocha(EsJefe ? "#33A78BFA" : "#33F59E0B");
    public IBrush RolBorde => Paleta.Brocha(EsJefe ? "#99A78BFA" : "#99F59E0B");
}
