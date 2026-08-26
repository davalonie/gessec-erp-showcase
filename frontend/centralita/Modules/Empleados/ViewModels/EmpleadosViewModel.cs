using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Media;
using centralita.Core.Auth;
using centralita.Core.Services;
using centralita.Core.ViewModels;
using centralita.Modules.Empleados.Services;
using centralita.ViewModels;

namespace centralita.Modules.Empleados.ViewModels;

public partial class EmpleadosViewModel : ListadoPaginadoViewModel<EmpleadoItem>
{
    internal static readonly IBrush ColorInfo = new SolidColorBrush(Color.Parse("#2563EB"));
    internal static readonly IBrush ColorCorrecto = new SolidColorBrush(Color.Parse("#10B981"));
    internal static readonly IBrush ColorAviso = new SolidColorBrush(Color.Parse("#F59E0B"));
    internal static readonly IBrush ColorError = new SolidColorBrush(Color.Parse("#EF4444"));

    private EmpleadoItem? _seleccionado;

    private string _rolFiltro = "Todos";
    private string _textoBusqueda = string.Empty;

    private string _mensajeUsuario = string.Empty;
    private bool _mensajeUsuarioVisible;
    private IBrush _colorMensajeUsuario = ColorInfo;


    // Totales globales (no de la página): vienen embebidos en /empleados/listado.
    private int _totalActivos;
    private int _totalAusencias;
    private int _totalConCuenta;

    public EmpleadosViewModel(EmpleadosApiService empleadosApiService, ISessionCoordinator session,IApplicationClock clock)
    {
        _empleadosApiService = empleadosApiService;
        _session = session;
        _clock = clock;
        Empleados = new ObservableCollection<EmpleadoItem>();

        RolesFiltro = new ObservableCollection<string>
        {
            "Todos", "Operador", "Jefe de seguridad", "RRHH", "Vigilante"
        };

        LimpiarFiltrosCommand = new RelayCommand(LimpiarFiltros);
        RevisarHabilitacionesCommand = new AsyncRelayCommand(AbrirRevisionHabilitacionesAsync);
        CerrarRevisionHabilitacionesCommand = new RelayCommand(() => MostrarRevisionHabilitaciones = false);
        HabilitacionesProximas = new ObservableCollection<HabilitacionProximaItem>();
        AbrirBajasCommand=new AsyncRelayCommand(AbrirBajasAsync);CerrarBajasCommand=new RelayCommand(()=>MostrarBajas=false);AbrirBajaCommand=new RelayCommand(()=>{MotivoBaja=ErrorBaja=string.Empty;MostrarConfirmacionBaja=true;});CancelarBajaCommand=new RelayCommand(()=>MostrarConfirmacionBaja=false);DarDeBajaCommand=new AsyncRelayCommand(DarDeBajaAsync);RegistrosBaja=[];

        InicializarFormularios();
    }

    public ObservableCollection<EmpleadoItem> Empleados { get; }

    public ObservableCollection<string> RolesFiltro { get; }

    public ICommand LimpiarFiltrosCommand { get; }
    public ICommand RevisarHabilitacionesCommand { get; }
    public ICommand CerrarRevisionHabilitacionesCommand { get; }
    public ObservableCollection<HabilitacionProximaItem> HabilitacionesProximas { get; }
    private bool _mostrarRevisionHabilitaciones;
    public bool MostrarRevisionHabilitaciones
    {
        get => _mostrarRevisionHabilitaciones;
        set => SetProperty(ref _mostrarRevisionHabilitaciones, value);
    }
    public bool NoHayHabilitacionesProximas => HabilitacionesProximas.Count == 0;
    public string TextoUmbralHabilitaciones { get; private set; } = string.Empty;
    public ICommand AbrirBajasCommand{get;}public ICommand CerrarBajasCommand{get;}public ICommand AbrirBajaCommand{get;}public ICommand CancelarBajaCommand{get;}public ICommand DarDeBajaCommand{get;}public ObservableCollection<RegistroBajaItem> RegistrosBaja{get;}
    private bool _mostrarBajas;public bool MostrarBajas{get=>_mostrarBajas;set=>SetProperty(ref _mostrarBajas,value);}private bool _mostrarConfirmacionBaja;public bool MostrarConfirmacionBaja{get=>_mostrarConfirmacionBaja;set=>SetProperty(ref _mostrarConfirmacionBaja,value);}public string MotivoBaja{get;set;}=string.Empty;public string ErrorBaja{get;set;}=string.Empty;
    private async Task AbrirBajasAsync(){if(!EsAdmin)return;MostrarBajas=true;await CargarBajasAsync();}private async Task CargarBajasAsync(){RegistrosBaja.Clear();foreach(EmpleadoDto x in await _empleadosApiService.GetInactivosAsync())RegistrosBaja.Add(new(x.Id,$"{x.Nombre} {x.Apellidos}".Trim(),x.Nif,ReactivarAsync));}private async Task ReactivarAsync(long id){await _empleadosApiService.ReactivarAsync(id);await Task.WhenAll(CargarEmpleadosAsync(),CargarBajasAsync());}
    private async Task DarDeBajaAsync(){if(!EsAdmin||Seleccionado is null)return;if(string.IsNullOrWhiteSpace(MotivoBaja)){ErrorBaja="Indica el motivo de la baja.";OnPropertyChanged(nameof(ErrorBaja));return;}await _empleadosApiService.DarDeBajaAsync(Seleccionado.Id,MotivoBaja.Trim());MostrarConfirmacionBaja=false;Seleccionado=null;await CargarEmpleadosAsync();}

    private async Task AbrirRevisionHabilitacionesAsync()
    {
        int dias = int.TryParse(ConfiguracionApp.Cargar().DiasAvisoHabilitacion, out int configurados)
            ? Math.Clamp(configurados, 1, 365)
            : 30;
        try
        {
            List<HabilitacionDto> proximas = await _empleadosApiService.GetHabilitacionesProximasAsync(dias);
            HabilitacionesProximas.Clear();
            foreach (HabilitacionDto habilitacion in proximas)
                HabilitacionesProximas.Add(new HabilitacionProximaItem(habilitacion, _clock.Today));

            TextoUmbralHabilitaciones = $"Caducan hoy o durante los próximos {dias} días";
            OnPropertyChanged(nameof(TextoUmbralHabilitaciones));
            OnPropertyChanged(nameof(NoHayHabilitacionesProximas));
            MostrarRevisionHabilitaciones = true;
        }
        catch (Exception ex)
        {
            NotificationService.Error("No se pudieron revisar las habilitaciones", MensajeCarga(ex));
        }
    }

    public bool PuedeGestionarEmpleados =>
        _session.Role is RolUsuario.Admin or RolUsuario.Operador;

    public bool EsAdmin => _session.IsAdmin;

    public string RolSesionTexto => $"Sesión: {_session.UserName} · {_session.Role.Nombre()}";

    public EmpleadoItem? Seleccionado
    {
        get => _seleccionado;
        set
        {
            if (SetProperty(ref _seleccionado, value))
            {
                OnPropertyChanged(nameof(HaySeleccion));
                RefrescarComandosFormularios();
                if (value != null && !value.DetalleCargado)
                    _ = CargarDetalleAsync(value);
            }
        }
    }

    public bool HaySeleccion => Seleccionado != null;

    public string RolFiltro
    {
        get => _rolFiltro;
        set
        {
            if (SetProperty(ref _rolFiltro, value))
            {
                _paginaActual = 0;
                _ = CargarEmpleadosAsync();
            }
        }
    }

    public string TextoBusqueda
    {
        get => _textoBusqueda;
        set
        {
            if (SetProperty(ref _textoBusqueda, value))
                DispararBusquedaConRetardo();
        }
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

    public int TotalEmpleados => _totalElementos;

    public int TotalActivos => _totalActivos;

    public int TotalAusencias => _totalAusencias;

    public int TotalConCuenta => _totalConCuenta;

    public string TextoMostrando =>
        _totalPaginas > 1
            ? $"Página {_paginaActual + 1} de {_totalPaginas} · {_totalElementos} empleados"
            : $"{Empleados.Count} empleados";

    protected override Task RecargarAsync() => CargarEmpleadosAsync();

    public async Task CargarEmpleadosAsync()
    {
        try
        {
            EstaCargando = true;

            string? tipoParam = RolFiltro == "Todos" ? null : MapearTipoFiltroAEnum(RolFiltro);
            string? busquedaParam = string.IsNullOrWhiteSpace(TextoBusqueda) ? null : TextoBusqueda.Trim();

            // Una sola petición: página + estadísticas globales.
            EmpleadoListadoRespuesta pagina =
                await _empleadosApiService.GetListadoAsync(_paginaActual, TamanoPagina, busquedaParam, tipoParam);

            if (pagina.Content.Count == 0 && _paginaActual > 0) { _paginaActual--; await CargarEmpleadosAsync(); return; }

            _totalPaginas = pagina.TotalPages;
            _totalElementos = pagina.TotalElements;
            _totalActivos = (int)pagina.Estadisticas.Activos;
            _totalAusencias = (int)pagina.Estadisticas.Ausencias;
            _totalConCuenta = (int)pagina.Estadisticas.ConCuenta;

            Empleados.Clear();
            foreach (EmpleadoListadoApiDto dto in pagina.Content)
            {
                EmpleadoItem item = new EmpleadoItem(dto);
                Empleados.Add(item);
            }

            Seleccionado = Empleados.Count > 0 ? Empleados[0] : null;
            RefrescarTotales();
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            Empleados.Clear();
            _totalActivos = _totalAusencias = _totalConCuenta = 0;
            RefrescarTotales();
            await MostrarMensajeAsync(MensajeCarga(ex), ColorError);
        }
        finally
        {
            EstaCargando = false;
        }
    }

    public async Task AbrirPorIdAsync(long empleadoId)
    {
        EmpleadoListadoRespuesta listado = await _empleadosApiService.GetListadoAsync(0, 200);
        EmpleadoListadoApiDto? dto = listado.Content.Find(e => e.Id == empleadoId);
        if (dto == null)
        {
            NotificationService.Aviso("Empleado no disponible", "El empleado ya no existe o no está accesible.");
            return;
        }
        EmpleadoItem item = new(dto);
        Empleados.Clear();
        Empleados.Add(item);
        Seleccionado = item;
    }

    private async Task CargarDetalleAsync(EmpleadoItem item)
    {
        if (item.DetalleCargando || item.DetalleCargado) return;
        item.DetalleCargando = true;
        try
        {
            EmpleadoDetalleRespuesta detalle = await _empleadosApiService.GetDetalleAsync(item.Id);
            item.AplicarDisponibilidades(detalle.Disponibilidades,_clock.Today);
            item.AplicarHabilitaciones(detalle.Habilitaciones,_clock.Today);

            item.DetalleCargado = true;
        }
        catch (Exception ex)
        {
            AppLog.Error($"Detalle del empleado {item.Id}", ex);
            NotificationService.Aviso("Detalle incompleto", "No se pudo cargar toda la información del empleado.");
            item.DetalleCargado = true;
        }
        finally
        {
            item.DetalleCargando = false;
        }
    }

    private static string MensajeCarga(Exception ex)
    {
        if (ex is HttpRequestException httpEx)
        {
            if (httpEx.StatusCode == System.Net.HttpStatusCode.Forbidden)
                return "No tienes permisos para ver los empleados (requiere OPERADOR o ADMIN).";
            if (httpEx.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                return "Tu sesión no es válida o ha caducado. Vuelve a iniciar sesión.";
        }
        return "No se pudieron cargar los empleados. ¿Está el backend en marcha?";
    }

    private void LimpiarFiltros()
    {
        _paginaActual = 0;
        _rolFiltro = "Todos";
        OnPropertyChanged(nameof(RolFiltro));
        _textoBusqueda = string.Empty;
        OnPropertyChanged(nameof(TextoBusqueda));
        _ = CargarEmpleadosAsync();
    }

    private void RefrescarTotales()
    {
        OnPropertyChanged(nameof(TotalEmpleados));
        OnPropertyChanged(nameof(TotalActivos));
        OnPropertyChanged(nameof(TotalAusencias));
        OnPropertyChanged(nameof(TotalConCuenta));
        OnPropertyChanged(nameof(TextoMostrando));
        RefrescarPaginacion();
    }

    private static string? MapearTipoFiltroAEnum(string display) => display switch
    {
        "Operador" => "OPERADOR",
        "Jefe de seguridad" => "JEFE_DE_SEGURIDAD",
        "RRHH" => "RRHH",
        "Vigilante" => "VIGILANTE",
        _ => null
    };

    internal Task MostrarMensajeAsync(string mensaje, IBrush color)
    {
        if (ReferenceEquals(color, ColorError))
            NotificationService.Error("Operación no completada", mensaje);
        else if (ReferenceEquals(color, ColorAviso))
            NotificationService.Aviso("Aviso", mensaje);
        else
            NotificationService.Exito("Operación realizada", mensaje);
        return Task.CompletedTask;
    }
}

public class EmpleadoItem : ViewModelBase
{
    private const int TamanoHistorial = 5;
    private readonly EmpleadoListadoApiDto _dto;
    private string _situacion;
    private readonly List<AusenciaItem> _ausenciasTodas = new();
    private readonly List<HabilitacionItem> _habilitacionesTodas = new();
    private int _paginaAusencias;
    private int _paginaHabilitaciones;

    public EmpleadoItem(EmpleadoListadoApiDto dto)
    {
        _dto = dto;
        _situacion = SituacionVisual(dto.Situacion);
        AusenciasAnteriorCommand = new RelayCommand(() => { _paginaAusencias--; RefrescarAusencias(); }, () => _paginaAusencias > 0);
        AusenciasSiguienteCommand = new RelayCommand(() => { _paginaAusencias++; RefrescarAusencias(); }, () => _paginaAusencias < TotalPaginasAusencias - 1);
        HabilitacionesAnteriorCommand = new RelayCommand(() => { _paginaHabilitaciones--; RefrescarHabilitaciones(); }, () => _paginaHabilitaciones > 0);
        HabilitacionesSiguienteCommand = new RelayCommand(() => { _paginaHabilitaciones++; RefrescarHabilitaciones(); }, () => _paginaHabilitaciones < TotalPaginasHabilitaciones - 1);
    }

    public bool DetalleCargado { get; set; }
    public bool DetalleCargando { get; set; }

    // ---- Datos del empleado ----
    public long Id => _dto.Id;
    public string Nif => _dto.Nif;
    public string Nombre => _dto.Nombre;
    public string Apellidos => _dto.Apellidos;
    public string Telefono => _dto.Telefono;
    public string Domicilio => _dto.Domicilio;
    public string TipoEmpleado => TipoEmpleadoNombre(_dto.TipoEmpleado);
    public string FechaAlta => FormatearFecha(_dto.FechaAltaEmpresa);

    // ---- Cuenta (del listado, sin petición extra) ----
    public bool TieneCuenta => _dto.CuentaId != null;
    public long? CuentaId => _dto.CuentaId;
    public string? Usuario => _dto.Username;
    public string? Authority => _dto.Authority;
    public bool CuentaActiva => _dto.CuentaActiva ?? false;
    public string CuentaEstadoEtiqueta => !TieneCuenta ? "Sin cuenta" : (CuentaActiva ? "Cuenta activa" : "Cuenta deshabilitada");
    public string TextoBotonCuenta => TieneCuenta ? "Modificar cuenta de acceso" : "Crear cuenta de acceso";
    public string? Rol => _dto.Authority != null
        ? RolUsuarioExtensiones.DesdeClaim(_dto.Authority).Nombre()
        : null;

    // ---- Situación ----
    public string Situacion
    {
        get => _situacion;
        set
        {
            if (SetProperty(ref _situacion, value))
            {
                OnPropertyChanged(nameof(SituacionFg));
                OnPropertyChanged(nameof(SituacionBg));
                OnPropertyChanged(nameof(SituacionBorde));
            }
        }
    }

    // ---- Presentación ----
    public string NombreCompleto => $"{Nombre} {Apellidos}".Trim();
    public string CuentaResumen => TieneCuenta ? $"{Usuario} · {Rol}" : "Sin cuenta de acceso";
    public string CuentaEtiqueta => TieneCuenta ? "Con cuenta" : "Sin cuenta";

    public IBrush CuentaFg => Paleta.Brocha(TieneCuenta ? "#10B981" : "#94A3B8");
    public IBrush CuentaBg => Paleta.Brocha(TieneCuenta ? "#3310B981" : "#1A94A3B8");
    public IBrush CuentaBorde => Paleta.Brocha(TieneCuenta ? "#9910B981" : "#6694A3B8");

    public void VincularCuenta(CuentaDto? cuenta)
    {
        OnPropertyChanged(nameof(TieneCuenta));
        OnPropertyChanged(nameof(Usuario));
        OnPropertyChanged(nameof(Rol));
        OnPropertyChanged(nameof(CuentaResumen));
        OnPropertyChanged(nameof(CuentaEtiqueta));
        OnPropertyChanged(nameof(CuentaFg));
        OnPropertyChanged(nameof(CuentaBg));
        OnPropertyChanged(nameof(CuentaBorde));
        OnPropertyChanged(nameof(CuentaActiva));
        OnPropertyChanged(nameof(CuentaEstadoEtiqueta));
        OnPropertyChanged(nameof(CuentaId));
        OnPropertyChanged(nameof(TextoBotonCuenta));
    }

    private static string TipoEmpleadoNombre(string? tipo) => tipo switch
    {
        "OPERADOR" => "Operador",
        "JEFE_DE_SEGURIDAD" => "Jefe de seguridad",
        "RRHH" => "RRHH",
        "VIGILANTE" => "Vigilante",
        _ => tipo ?? string.Empty
    };

    private static string FormatearFecha(string? iso)
    {
        if (string.IsNullOrWhiteSpace(iso)) return "-";
        return DateTime.TryParse(iso, out DateTime fecha) ? fecha.ToString("dd/MM/yyyy") : iso;
    }

    private static string SituacionVisual(string? situacion) => situacion switch
    {
        "BAJA_MEDICA" => "Baja médica",
        "VACACIONES" => "Vacaciones",
        "PERMISO" => "Permiso",
        "EXCEDENCIA" => "Excedencia",
        "BAJA_DEFINITIVA" => "Baja definitiva",
        "ACTIVO" or null => "Activo",
        _ => situacion
    };

    public IBrush SituacionFg => Paleta.Brocha(Situacion switch
    {
        "Activo" => "#10B981",
        "Baja médica" or "Baja definitiva" => "#EF4444",
        "Vacaciones" or "Permiso" => "#F59E0B",
        _ => "#94A3B8"
    });

    public IBrush SituacionBg => Paleta.Brocha(Situacion switch
    {
        "Activo" => "#3310B981",
        "Baja médica" or "Baja definitiva" => "#33EF4444",
        "Vacaciones" or "Permiso" => "#33F59E0B",
        _ => "#1A94A3B8"
    });

    public IBrush SituacionBorde => Paleta.Brocha(Situacion switch
    {
        "Activo" => "#9910B981",
        "Baja médica" or "Baja definitiva" => "#99EF4444",
        "Vacaciones" or "Permiso" => "#99F59E0B",
        _ => "#6694A3B8"
    });

    public IBrush RolFg => Paleta.Brocha(_dto.TipoEmpleado switch
    {
        "OPERADOR" => "#60A5FA",
        "JEFE_DE_SEGURIDAD" => "#A78BFA",
        "RRHH" => "#2DD4BF",
        "VIGILANTE" => "#F59E0B",
        _ => "#94A3B8"
    });

    public IBrush RolBg => Paleta.Brocha(_dto.TipoEmpleado switch
    {
        "OPERADOR" => "#3360A5FA",
        "JEFE_DE_SEGURIDAD" => "#33A78BFA",
        "RRHH" => "#332DD4BF",
        "VIGILANTE" => "#33F59E0B",
        _ => "#1A94A3B8"
    });

    public IBrush RolBorde => Paleta.Brocha(_dto.TipoEmpleado switch
    {
        "OPERADOR" => "#9960A5FA",
        "JEFE_DE_SEGURIDAD" => "#99A78BFA",
        "RRHH" => "#992DD4BF",
        "VIGILANTE" => "#99F59E0B",
        _ => "#6694A3B8"
    });

    // ---- Disponibilidades (detalle, bajo demanda) ----
    public ObservableCollection<AusenciaItem> Ausencias { get; } = new();
    public ICommand AusenciasAnteriorCommand { get; }
    public ICommand AusenciasSiguienteCommand { get; }
    public int TotalPaginasAusencias => Math.Max(1, (int)Math.Ceiling(_ausenciasTodas.Count / (double)TamanoHistorial));
    public string PaginaAusenciasTexto => $"{_paginaAusencias + 1}/{TotalPaginasAusencias}";
    public bool PaginarAusencias => _ausenciasTodas.Count > TamanoHistorial;

    public long? DisponibilidadActivaId { get; private set; }
    public bool AusenciaActivaEsVacaciones { get; private set; }
    public string SituacionInfo { get; private set; } = string.Empty;
    public bool EstaDeAusencia => Situacion != "Activo";
    public bool TieneHistorialAusencias => Ausencias.Count > 0;

    public void AplicarDisponibilidades(List<DisponibilidadDto> disponibilidades,DateTime today)
    {
        _ausenciasTodas.Clear();
        disponibilidades.Sort((a, b) => string.CompareOrdinal(b.FechaInicio ?? "", a.FechaInicio ?? ""));
        DateTime hoy = today;
        DisponibilidadDto? activa = null;

        foreach (DisponibilidadDto d in disponibilidades)
        {
            _ausenciasTodas.Add(new AusenciaItem(d));
            if (string.Equals(d.TipoDisponibilidad, "EN_ACTIVO", StringComparison.OrdinalIgnoreCase))
                continue;
            bool iniciada = DateTime.TryParse(d.FechaInicio, out DateTime ini) && ini.Date <= hoy;
            bool noTerminada = string.IsNullOrWhiteSpace(d.FechaFin)
                || (DateTime.TryParse(d.FechaFin, out DateTime fin) && fin.Date >= hoy);
            if (iniciada && noTerminada)
            {
                if (activa == null || string.CompareOrdinal(d.FechaInicio ?? "", activa.FechaInicio ?? "") > 0)
                    activa = d;
            }
        }

        if (activa != null)
        {
            DisponibilidadActivaId = activa.Id;
            AusenciaActivaEsVacaciones = string.Equals(activa.TipoDisponibilidad, "VACACIONES", StringComparison.OrdinalIgnoreCase);
            Situacion = AusenciaItem.TipoVisualDe(activa.TipoDisponibilidad);
            SituacionInfo = string.IsNullOrWhiteSpace(activa.FechaFin)
                ? $"Desde {AusenciaItem.Fecha(activa.FechaInicio)} · indefinida"
                : $"{AusenciaItem.Fecha(activa.FechaInicio)} — {AusenciaItem.Fecha(activa.FechaFin)}";
        }
        else
        {
            DisponibilidadActivaId = null;
            AusenciaActivaEsVacaciones = false;
            Situacion = "Activo";
            SituacionInfo = string.Empty;
        }

        OnPropertyChanged(nameof(SituacionInfo));
        OnPropertyChanged(nameof(EstaDeAusencia));
        OnPropertyChanged(nameof(TieneHistorialAusencias));
        OnPropertyChanged(nameof(DisponibilidadActivaId));
        _paginaAusencias = 0;
        RefrescarAusencias();
    }

    private void RefrescarAusencias()
    {
        Ausencias.Clear();
        int desde = _paginaAusencias * TamanoHistorial;
        for (int i = desde; i < Math.Min(desde + TamanoHistorial, _ausenciasTodas.Count); i++) Ausencias.Add(_ausenciasTodas[i]);
        OnPropertyChanged(nameof(PaginaAusenciasTexto));
        OnPropertyChanged(nameof(PaginarAusencias));
        (AusenciasAnteriorCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (AusenciasSiguienteCommand as RelayCommand)?.RaiseCanExecuteChanged();
    }

    // ---- Habilitaciones (detalle, bajo demanda) ----
    public ObservableCollection<HabilitacionItem> Habilitaciones { get; } = new();
    public ICommand HabilitacionesAnteriorCommand { get; }
    public ICommand HabilitacionesSiguienteCommand { get; }
    public int TotalPaginasHabilitaciones => Math.Max(1, (int)Math.Ceiling(_habilitacionesTodas.Count / (double)TamanoHistorial));
    public string PaginaHabilitacionesTexto => $"{_paginaHabilitaciones + 1}/{TotalPaginasHabilitaciones}";
    public bool PaginarHabilitaciones => _habilitacionesTodas.Count > TamanoHistorial;

    public bool TieneHabilitaciones => Habilitaciones.Count > 0;

    public void AplicarHabilitaciones(List<HabilitacionDto> habilitaciones,DateTime today)
    {
        _habilitacionesTodas.Clear();
        habilitaciones.Sort((a, b) => string.CompareOrdinal(b.FechaCaducidad ?? "", a.FechaCaducidad ?? ""));
        foreach (HabilitacionDto h in habilitaciones)
            _habilitacionesTodas.Add(new HabilitacionItem(h,today));
        _paginaHabilitaciones = 0;
        RefrescarHabilitaciones();
        OnPropertyChanged(nameof(TieneHabilitaciones));
    }

    private void RefrescarHabilitaciones()
    {
        Habilitaciones.Clear();
        int desde = _paginaHabilitaciones * TamanoHistorial;
        for (int i = desde; i < Math.Min(desde + TamanoHistorial, _habilitacionesTodas.Count); i++) Habilitaciones.Add(_habilitacionesTodas[i]);
        OnPropertyChanged(nameof(PaginaHabilitacionesTexto));
        OnPropertyChanged(nameof(PaginarHabilitaciones));
        (HabilitacionesAnteriorCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (HabilitacionesSiguienteCommand as RelayCommand)?.RaiseCanExecuteChanged();
    }
}

public sealed class HabilitacionProximaItem
{
    public HabilitacionProximaItem(HabilitacionDto dto, DateTime hoy)
    {
        Empleado = dto.Empleado is null
            ? "Empleado no disponible"
            : $"{dto.Empleado.Nombre} {dto.Empleado.Apellidos}".Trim();
        Nif = dto.Empleado?.Nif ?? "-";
        Categoria = string.IsNullOrWhiteSpace(dto.CategoriaProfesional) ? "-" : dto.CategoriaProfesional;
        if (DateTime.TryParse(dto.FechaCaducidad, out DateTime fecha))
        {
            Caducidad = fecha.ToString("dd/MM/yyyy");
            int restantes = Math.Max(0, (fecha.Date - hoy.Date).Days);
            Plazo = restantes == 0 ? "Caduca hoy" : $"Quedan {restantes} días";
        }
        else
        {
            Caducidad = "-";
            Plazo = string.Empty;
        }
    }

    public string Empleado { get; }
    public string Nif { get; }
    public string Categoria { get; }
    public string Caducidad { get; }
    public string Plazo { get; }
}

public class HabilitacionItem
{
    private readonly HabilitacionDto _dto;
    private readonly DateTime _today;

    public HabilitacionItem(HabilitacionDto dto,DateTime today) { _dto = dto;_today=today; }

    public string Categoria => string.IsNullOrWhiteSpace(_dto.CategoriaProfesional) ? "-" : _dto.CategoriaProfesional!;
    public string Periodo => $"{Fecha(_dto.FechaObtencion)} — {Fecha(_dto.FechaCaducidad)}";
    public string Estado => Caducada ? "Caducada" : ProximaACaducar ? "Próxima a caducar" : "Vigente";
    public IBrush EstadoFg => Paleta.Brocha(Caducada ? "#EF4444" : ProximaACaducar ? "#F59E0B" : "#10B981");
    public IBrush EstadoBg => Paleta.Brocha(Caducada ? "#33EF4444" : ProximaACaducar ? "#33F59E0B" : "#3310B981");
    public IBrush EstadoBorde => Paleta.Brocha(Caducada ? "#99EF4444" : ProximaACaducar ? "#99F59E0B" : "#9910B981");

    private bool Caducada =>
        !DateTime.TryParse(_dto.FechaCaducidad, out DateTime f) || f.Date < _today;
    private bool ProximaACaducar
    {
        get
        {
            if (!DateTime.TryParse(_dto.FechaCaducidad, out DateTime f)) return false;
            if (!int.TryParse(ConfiguracionApp.Cargar().DiasAvisoHabilitacion, out int dias)) dias = 30;
            return (f.Date - _today).Days <= dias;
        }
    }

    private static string Fecha(string? iso) =>
        !string.IsNullOrWhiteSpace(iso) && DateTime.TryParse(iso, out DateTime f) ? f.ToString("dd/MM/yyyy") : "-";
}

public class AusenciaItem
{
    private readonly DisponibilidadDto _dto;

    public AusenciaItem(DisponibilidadDto dto) { _dto = dto; }

    public string Tipo => TipoVisualDe(_dto.TipoDisponibilidad);
    public string Periodo => string.IsNullOrWhiteSpace(_dto.FechaFin)
        ? $"{Fecha(_dto.FechaInicio)} — indefinida"
        : $"{Fecha(_dto.FechaInicio)} — {Fecha(_dto.FechaFin)}";
    public string Estado => _dto.Aprobada ? "Aprobada" : "Pendiente";
    public IBrush EstadoFg => Paleta.Brocha(_dto.Aprobada ? "#047857" : "#92400E");

    public static string TipoVisualDe(string? tipo) => tipo switch
    {
        "BAJA_MEDICA" => "Baja médica",
        "VACACIONES" => "Vacaciones",
        "PERMISO" => "Permiso",
        "EXCEDENCIA" => "Excedencia",
        "EN_ACTIVO" => "Activo",
        "BAJA_DEFINITIVA" => "Baja definitiva",
        _ => tipo ?? "-"
    };

    public static string Fecha(string? iso) =>
        !string.IsNullOrWhiteSpace(iso) && DateTime.TryParse(iso, out DateTime f) ? f.ToString("dd/MM/yyyy") : "-";
}
