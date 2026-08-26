using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Media;
using centralita.Core.Services;
using centralita.Modules.Empleados.Services;
using centralita.ViewModels;

namespace centralita.Modules.Empleados.ViewModels;

public partial class EmpleadosViewModel
{
    private readonly EmpleadosApiService _empleadosApiService;
    private readonly centralita.Core.Auth.ISessionCoordinator _session;
    private readonly centralita.Core.Services.IApplicationClock _clock;

    // ---- Nuevo empleado ----
    private bool _mostrarFormEmpleado;
    private string _nuevoNif = string.Empty;
    private string _nuevoNombre = string.Empty;
    private string _nuevoApellidos = string.Empty;
    private string _nuevoTelefono = string.Empty;
    private string _nuevoDomicilio = string.Empty;
    private string _nuevaFechaAlta = string.Empty;
    private string _nuevoTipoEmpleado = "Operador";
    private bool _crearCuentaConEmpleado;
    private string _nuevoUsuarioCuenta = string.Empty;
    private string _nuevaPasswordCuenta = string.Empty;
    private string _confirmacionPasswordCuenta = string.Empty;
    private string _mensajeNuevoEmpleado = string.Empty;
    private bool _mensajeNuevoEmpleadoVisible;

    // ---- Ausencia / vacaciones ----
    private bool _mostrarFormAusencia;
    private string _tipoAusencia = "Vacaciones";
    private string _fechaInicioAusencia = string.Empty;
    private string _fechaFinAusencia = string.Empty;

    // ---- Cuenta ----
    private bool _mostrarFormCuenta;
    private bool _modoModificarCuenta;
    private long? _cuentaEnEdicionId;
    private string _cuentaUsuario = string.Empty;
    private string _cuentaPassword = string.Empty;
    private string _cuentaAuthority = "Operador";
    private string _mensajeFormCuenta = string.Empty;
    private bool _mensajeFormCuentaVisible;
    private IBrush _colorMensajeFormCuenta = ColorError;

    public ObservableCollection<string> TiposEmpleadoForm { get; } =
        new() { "Operador", "Jefe de seguridad", "RRHH", "Vigilante" };

    public ObservableCollection<string> TiposAusenciaForm { get; } =
        new() { "Vacaciones", "Baja médica", "Permiso", "Excedencia" };

    public ObservableCollection<string> AuthoritiesForm { get; } =
        new() { "Operador", "Jefe de seguridad", "RRHH", "Vigilante", "Administrador" };

    public ICommand AbrirNuevoEmpleadoCommand { get; private set; } = null!;
    public ICommand CancelarNuevoEmpleadoCommand { get; private set; } = null!;
    public ICommand GuardarNuevoEmpleadoCommand { get; private set; } = null!;

    public ICommand AbrirAusenciaCommand { get; private set; } = null!;
    public ICommand CancelarAusenciaCommand { get; private set; } = null!;
    public ICommand GuardarAusenciaCommand { get; private set; } = null!;
    public ICommand TerminarAusenciaCommand { get; private set; } = null!;

    public ICommand AbrirCuentaCommand { get; private set; } = null!;
    public ICommand CancelarCuentaCommand { get; private set; } = null!;
    public ICommand GuardarCuentaCommand { get; private set; } = null!;

    private void InicializarFormularios()
    {
        AbrirNuevoEmpleadoCommand = new RelayCommand(AbrirNuevoEmpleado, () => PuedeGestionarEmpleados);
        CancelarNuevoEmpleadoCommand = new RelayCommand(() => MostrarFormEmpleado = false);
        GuardarNuevoEmpleadoCommand = new AsyncRelayCommand(GuardarNuevoEmpleadoAsync);

        AbrirAusenciaCommand = new RelayCommand(AbrirAusencia, () => PuedeGestionarEmpleados && Seleccionado != null);
        CancelarAusenciaCommand = new RelayCommand(() => MostrarFormAusencia = false);
        GuardarAusenciaCommand = new AsyncRelayCommand(GuardarAusenciaAsync);
        TerminarAusenciaCommand = new AsyncRelayCommand(TerminarAusenciaAsync,
            () => PuedeGestionarEmpleados && Seleccionado?.DisponibilidadActivaId != null);

        AbrirCuentaCommand = new RelayCommand(AbrirCuenta, () => EsAdmin && Seleccionado != null);
        CancelarCuentaCommand = new RelayCommand(() => MostrarFormCuenta = false);
        GuardarCuentaCommand = new AsyncRelayCommand(GuardarCuentaAsync);

        AbrirHabilitacionCommand = new RelayCommand(AbrirHabilitacion, () => PuedeGestionarEmpleados && Seleccionado != null);
        CancelarHabilitacionCommand = new RelayCommand(() => MostrarFormHabilitacion = false);
        GuardarHabilitacionCommand = new AsyncRelayCommand(GuardarHabilitacionAsync);
    }

    private void RefrescarComandosFormularios()
    {
        (AbrirAusenciaCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (TerminarAusenciaCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (AbrirCuentaCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (AbrirHabilitacionCommand as RelayCommand)?.RaiseCanExecuteChanged();
    }

    // =====================  HABILITACIÓN (TIP)  =====================

    private bool _mostrarFormHabilitacion;
    private string _habCategoria = "Vigilante de seguridad";
    private string _habObtencion = string.Empty;
    private string _habCaducidad = string.Empty;
    private string _mensajeHabilitacion = string.Empty;
    private bool _mensajeHabilitacionVisible;

    public ObservableCollection<string> CategoriasHabilitacion { get; } =
        new() { "Vigilante de seguridad", "Escolta privado", "Vigilante de explosivos", "Guarda rural", "Jefe de seguridad" };

    public ICommand AbrirHabilitacionCommand { get; private set; } = null!;
    public ICommand CancelarHabilitacionCommand { get; private set; } = null!;
    public ICommand GuardarHabilitacionCommand { get; private set; } = null!;

    public bool MostrarFormHabilitacion { get => _mostrarFormHabilitacion; set => SetProperty(ref _mostrarFormHabilitacion, value); }
    public string HabCategoria { get => _habCategoria; set => SetProperty(ref _habCategoria, value); }
    public string HabObtencion { get => _habObtencion; set => SetProperty(ref _habObtencion, value); }
    public string HabCaducidad { get => _habCaducidad; set => SetProperty(ref _habCaducidad, value); }
    public string MensajeHabilitacion
    {
        get => _mensajeHabilitacion;
        set { if (SetProperty(ref _mensajeHabilitacion, value)) MensajeHabilitacionVisible = !string.IsNullOrWhiteSpace(value); }
    }
    public bool MensajeHabilitacionVisible { get => _mensajeHabilitacionVisible; set => SetProperty(ref _mensajeHabilitacionVisible, value); }

    public string HabilitacionEmpleadoTexto =>
        Seleccionado != null ? $"Empleado: {Seleccionado.NombreCompleto}" : "Selecciona un empleado";

    private void AbrirHabilitacion()
    {
        if (Seleccionado == null)
        {
            return;
        }

        HabCategoria = "Vigilante de seguridad";
        HabObtencion = _clock.Now.ToString("dd/MM/yyyy");
        HabCaducidad = _clock.Now.AddYears(5).ToString("dd/MM/yyyy");
        MensajeHabilitacion = string.Empty;
        OnPropertyChanged(nameof(HabilitacionEmpleadoTexto));
        MostrarFormHabilitacion = true;
    }

    private async Task GuardarHabilitacionAsync()
    {
        if (Seleccionado == null)
        {
            return;
        }

        string? obtIso = ANiso(HabObtencion);
        string? cadIso = ANiso(HabCaducidad);

        if (obtIso == null || cadIso == null)
        {
            MensajeHabilitacion = "Las fechas deben tener formato dd/mm/aaaa.";
            return;
        }

        if (string.IsNullOrWhiteSpace(HabCategoria))
        {
            MensajeHabilitacion = "Indica la categoría profesional.";
            return;
        }

        HabilitacionCreateRequest peticion = new HabilitacionCreateRequest
        {
            FechaObtencion = obtIso,
            FechaCaducidad = cadIso,
            CategoriaProfesional = HabCategoria,
            EmpleadoId = Seleccionado.Id
        };

        ResultadoOperacion resultado = await _empleadosApiService.CrearHabilitacionAsync(peticion);

        if (!resultado.Correcto)
        {
            MensajeHabilitacion = resultado.Mensaje;
            return;
        }

        long id = Seleccionado.Id;
        MostrarFormHabilitacion = false;
        await CargarEmpleadosAsync();
        ReseleccionarPorId(id);

        await MostrarMensajeAsync("Habilitación registrada.", ColorCorrecto);
    }

    // =====================  NUEVO EMPLEADO  =====================

    public bool MostrarFormEmpleado
    {
        get => _mostrarFormEmpleado;
        set => SetProperty(ref _mostrarFormEmpleado, value);
    }

    public string NuevoNif { get => _nuevoNif; set => SetProperty(ref _nuevoNif, value); }
    public string NuevoNombre { get => _nuevoNombre; set => SetProperty(ref _nuevoNombre, value); }
    public string NuevoApellidos { get => _nuevoApellidos; set => SetProperty(ref _nuevoApellidos, value); }
    public string NuevoTelefono { get => _nuevoTelefono; set => SetProperty(ref _nuevoTelefono, value); }
    public string NuevoDomicilio { get => _nuevoDomicilio; set => SetProperty(ref _nuevoDomicilio, value); }
    public string NuevaFechaAlta { get => _nuevaFechaAlta; set => SetProperty(ref _nuevaFechaAlta, value); }
    public string NuevoTipoEmpleado
    {
        get => _nuevoTipoEmpleado;
        set
        {
            if (SetProperty(ref _nuevoTipoEmpleado, value))
                OnPropertyChanged(nameof(NuevoRolCuentaTexto));
        }
    }
    public bool CrearCuentaConEmpleado { get => _crearCuentaConEmpleado; set => SetProperty(ref _crearCuentaConEmpleado, value); }
    public string NuevoUsuarioCuenta { get => _nuevoUsuarioCuenta; set => SetProperty(ref _nuevoUsuarioCuenta, value); }
    public string NuevaPasswordCuenta { get => _nuevaPasswordCuenta; set => SetProperty(ref _nuevaPasswordCuenta, value); }
    public string ConfirmacionPasswordCuenta { get => _confirmacionPasswordCuenta; set => SetProperty(ref _confirmacionPasswordCuenta, value); }
    public string MensajeNuevoEmpleado
    {
        get => _mensajeNuevoEmpleado;
        set
        {
            if (SetProperty(ref _mensajeNuevoEmpleado, value))
                MensajeNuevoEmpleadoVisible = !string.IsNullOrWhiteSpace(value);
        }
    }
    public bool MensajeNuevoEmpleadoVisible { get => _mensajeNuevoEmpleadoVisible; set => SetProperty(ref _mensajeNuevoEmpleadoVisible, value); }
    public string NuevoRolCuentaTexto => NuevoTipoEmpleado;

    private void AbrirNuevoEmpleado()
    {
        NuevoNif = string.Empty;
        NuevoNombre = string.Empty;
        NuevoApellidos = string.Empty;
        NuevoTelefono = string.Empty;
        NuevoDomicilio = string.Empty;
        NuevaFechaAlta = _clock.Now.ToString("dd/MM/yyyy");
        NuevoTipoEmpleado = "Operador";
        CrearCuentaConEmpleado = false;
        NuevoUsuarioCuenta = string.Empty;
        NuevaPasswordCuenta = string.Empty;
        ConfirmacionPasswordCuenta = string.Empty;
        MensajeNuevoEmpleado = string.Empty;
        MostrarFormEmpleado = true;
    }

    private async Task GuardarNuevoEmpleadoAsync()
    {
        if (string.IsNullOrWhiteSpace(NuevoNif) ||
            string.IsNullOrWhiteSpace(NuevoNombre) ||
            string.IsNullOrWhiteSpace(NuevoApellidos) ||
            string.IsNullOrWhiteSpace(NuevoTelefono) ||
            string.IsNullOrWhiteSpace(NuevoDomicilio))
        {
            _ = MostrarMensajeAsync("Completa todos los campos del empleado.", ColorAviso);
            return;
        }

        if (CrearCuentaConEmpleado)
        {
            if (!EsAdmin)
            {
                MensajeNuevoEmpleado = "Solo un administrador puede crear cuentas de acceso.";
                return;
            }
            string? errorCuenta = Validacion.Cuenta(NuevoUsuarioCuenta, NuevaPasswordCuenta, passwordObligatoria: true);
            if (errorCuenta != null)
            {
                MensajeNuevoEmpleado = errorCuenta;
                return;
            }
            if (!string.Equals(NuevaPasswordCuenta, ConfirmacionPasswordCuenta, System.StringComparison.Ordinal))
            {
                MensajeNuevoEmpleado = "Las contraseñas no coinciden.";
                return;
            }
        }

        EmpleadoCreateRequest peticion = new EmpleadoCreateRequest
        {
            Nif = NuevoNif.Trim(),
            Nombre = NuevoNombre.Trim(),
            Apellidos = NuevoApellidos.Trim(),
            Telefono = NuevoTelefono.Trim(),
            Domicilio = NuevoDomicilio.Trim(),
            TipoEmpleado = MapearTipoEmpleado(NuevoTipoEmpleado)
        };

        (ResultadoOperacion resultado, EmpleadoDto? empleadoCreado) =
            await _empleadosApiService.CrearEmpleadoDetalladoAsync(peticion);

        if (resultado.Correcto)
        {
            if (CrearCuentaConEmpleado)
            {
                if (empleadoCreado is null)
                {
                    MostrarFormEmpleado = false;
                    await CargarEmpleadosAsync();
                    await MostrarMensajeAsync("Empleado creado, pero no se pudo obtener su identificador para crear la cuenta.", ColorAviso);
                    return;
                }

                ResultadoOperacion resultadoCuenta = await _empleadosApiService.RegistrarCuentaAsync(new RegistroCuentaRequest
                {
                    Username = NuevoUsuarioCuenta.Trim(),
                    Password = NuevaPasswordCuenta,
                    Authority = MapearAuthority(NuevoRolCuentaTexto),
                    EmpleadoId = empleadoCreado.Id
                });
                if (!resultadoCuenta.Correcto)
                {
                    MostrarFormEmpleado = false;
                    await CargarEmpleadosAsync();
                    await MostrarMensajeAsync($"Empleado creado, pero la cuenta no pudo crearse: {resultadoCuenta.Mensaje}", ColorAviso);
                    return;
                }
            }

            MostrarFormEmpleado = false;
            await CargarEmpleadosAsync();
            await MostrarMensajeAsync(CrearCuentaConEmpleado
                ? "Empleado y cuenta de acceso creados correctamente."
                : resultado.Mensaje, ColorCorrecto);
        }
        else
        {
            MensajeNuevoEmpleado = resultado.Mensaje;
        }
    }

    private static string MapearTipoEmpleado(string display) => display switch
    {
        "Operador" => "OPERADOR",
        "Jefe de seguridad" => "JEFE_DE_SEGURIDAD",
        "RRHH" => "RRHH",
        "Vigilante" => "VIGILANTE",
        _ => "OPERADOR"
    };

    // =====================  AUSENCIA / VACACIONES  =====================

    public bool MostrarFormAusencia
    {
        get => _mostrarFormAusencia;
        set => SetProperty(ref _mostrarFormAusencia, value);
    }

    public string TipoAusencia { get => _tipoAusencia; set => SetProperty(ref _tipoAusencia, value); }
    public string FechaInicioAusencia { get => _fechaInicioAusencia; set => SetProperty(ref _fechaInicioAusencia, value); }
    public string FechaFinAusencia { get => _fechaFinAusencia; set => SetProperty(ref _fechaFinAusencia, value); }

    public string AusenciaEmpleadoTexto =>
        Seleccionado != null ? $"Empleado: {Seleccionado.NombreCompleto}" : "Selecciona un empleado";

    private void AbrirAusencia()
    {
        if (Seleccionado == null)
        {
            return;
        }

        TipoAusencia = "Vacaciones";
        FechaInicioAusencia = _clock.Now.ToString("dd/MM/yyyy");
        FechaFinAusencia = string.Empty;
        OnPropertyChanged(nameof(AusenciaEmpleadoTexto));
        MostrarFormAusencia = true;
    }

    private async Task GuardarAusenciaAsync()
    {
        if (Seleccionado == null)
        {
            return;
        }

        EmpleadoItem actual = Seleccionado;

        string? inicioIso = ANiso(FechaInicioAusencia);
        if (inicioIso == null)
        {
            await MostrarMensajeAsync("La fecha de inicio no es válida (dd/mm/aaaa).", ColorAviso);
            return;
        }

        string? finIso = null;
        if (!string.IsNullOrWhiteSpace(FechaFinAusencia))
        {
            finIso = ANiso(FechaFinAusencia);
            if (finIso == null)
            {
                await MostrarMensajeAsync("La fecha de fin no es válida (dd/mm/aaaa) o déjala vacía para indefinida.", ColorAviso);
                return;
            }
        }

        DisponibilidadCreateRequest peticion = new DisponibilidadCreateRequest
        {
            TipoDisponibilidad = MapearTipoAusencia(TipoAusencia),
            FechaInicio = inicioIso,
            FechaFin = finIso,
            Aprobada = true,
            EmpleadoId = actual.Id
        };

        ResultadoOperacion resultado = await _empleadosApiService.CrearDisponibilidadAsync(peticion);

        if (!resultado.Correcto)
        {
            await MostrarMensajeAsync(resultado.Mensaje, ColorError);
            return;
        }

        // Vacaciones / bajas ⇒ la cuenta de acceso queda deshabilitada.
        if (actual.TieneCuenta && actual.CuentaId != null && TipoAusencia != "Permiso")
        {
            await _empleadosApiService.SetCuentaActivaAsync(actual.CuentaId.Value, false);
        }

        MostrarFormAusencia = false;
        long id = actual.Id;
        await CargarEmpleadosAsync();
        ReseleccionarPorId(id);

        await MostrarMensajeAsync($"Ausencia registrada para {actual.NombreCompleto}.", ColorCorrecto);
    }

    private async Task TerminarAusenciaAsync()
    {
        EmpleadoItem? actual = Seleccionado;
        if (actual?.DisponibilidadActivaId == null)
        {
            return;
        }

        string hoyIso = _clock.Today.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        ResultadoOperacion resultado =
            await _empleadosApiService.TerminarDisponibilidadAsync(actual.DisponibilidadActivaId.Value, hoyIso);

        if (!resultado.Correcto)
        {
            await MostrarMensajeAsync(resultado.Mensaje, ColorError);
            return;
        }

        // Al reincorporarse, se rehabilita la cuenta de acceso.
        if (actual.TieneCuenta && actual.CuentaId != null && !actual.CuentaActiva)
        {
            await _empleadosApiService.SetCuentaActivaAsync(actual.CuentaId.Value, true);
        }

        long id = actual.Id;
        await CargarEmpleadosAsync();
        ReseleccionarPorId(id);

        await MostrarMensajeAsync($"Ausencia finalizada; {actual.NombreCompleto} vuelve a estar activo.", ColorCorrecto);
    }

    private void ReseleccionarPorId(long id)
    {
        foreach (EmpleadoItem e in Empleados)
        {
            if (e.Id == id)
            {
                Seleccionado = e;
                return;
            }
        }
    }

    private static string MapearTipoAusencia(string display) => display switch
    {
        "Vacaciones" => "VACACIONES",
        "Baja médica" => "BAJA_MEDICA",
        "Permiso" => "PERMISO",
        "Excedencia" => "EXCEDENCIA",
        "Baja definitiva" => "BAJA_DEFINITIVA",
        _ => "VACACIONES"
    };

    /// <summary>Convierte dd/MM/yyyy → yyyy-MM-dd (ISO). Devuelve null si no es válida.</summary>
    private static string? ANiso(string ddMMyyyy)
    {
        if (System.DateTime.TryParseExact(ddMMyyyy?.Trim(), "dd/MM/yyyy",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out System.DateTime fecha))
        {
            return fecha.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        }

        // También aceptamos ya-ISO por comodidad.
        if (System.DateTime.TryParse(ddMMyyyy?.Trim(), System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out System.DateTime iso))
        {
            return iso.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        }

        return null;
    }

    // =====================  CREAR CUENTA (solo admin)  =====================

    public bool MostrarFormCuenta
    {
        get => _mostrarFormCuenta;
        set => SetProperty(ref _mostrarFormCuenta, value);
    }

    public string CuentaUsuario { get => _cuentaUsuario; set => SetProperty(ref _cuentaUsuario, value); }
    public string CuentaPassword { get => _cuentaPassword; set => SetProperty(ref _cuentaPassword, value); }
    public string CuentaAuthority { get => _cuentaAuthority; set => SetProperty(ref _cuentaAuthority, value); }

    public string MensajeFormCuenta { get => _mensajeFormCuenta; set => SetProperty(ref _mensajeFormCuenta, value); }
    public bool MensajeFormCuentaVisible { get => _mensajeFormCuentaVisible; set => SetProperty(ref _mensajeFormCuentaVisible, value); }
    public IBrush ColorMensajeFormCuenta { get => _colorMensajeFormCuenta; set => SetProperty(ref _colorMensajeFormCuenta, value); }

    public bool ModoModificarCuenta
    {
        get => _modoModificarCuenta;
        private set
        {
            if (SetProperty(ref _modoModificarCuenta, value))
            {
                OnPropertyChanged(nameof(TituloFormCuenta));
                OnPropertyChanged(nameof(TextoBotonGuardarCuenta));
                OnPropertyChanged(nameof(PasswordHint));
            }
        }
    }

    public string TituloFormCuenta => ModoModificarCuenta ? "Modificar cuenta de acceso" : "Crear cuenta de acceso";
    public string TextoBotonGuardarCuenta => ModoModificarCuenta ? "Guardar cambios" : "Crear cuenta";
    public string PasswordHint => ModoModificarCuenta ? "Deja vacío para no cambiarla" : "Contraseña";

    public string CuentaEmpleadoTexto =>
        Seleccionado != null
            ? $"Se vinculará al empleado: {Seleccionado.NombreCompleto}"
            : "Cuenta sin empleado vinculado";

    private void AbrirCuenta()
    {
        if (Seleccionado == null)
        {
            return;
        }

        if (Seleccionado.TieneCuenta)
        {
            ModoModificarCuenta = true;
            _cuentaEnEdicionId = Seleccionado.CuentaId;
            CuentaUsuario = Seleccionado.Usuario ?? string.Empty;
            CuentaAuthority = ReverseAuthority(Seleccionado.Authority);
        }
        else
        {
            ModoModificarCuenta = false;
            _cuentaEnEdicionId = null;
            CuentaUsuario = string.Empty;
            CuentaAuthority = Seleccionado.TipoEmpleado;
        }

        CuentaPassword = string.Empty;
        MensajeFormCuentaVisible = false;
        OnPropertyChanged(nameof(CuentaEmpleadoTexto));
        MostrarFormCuenta = true;
    }

    private async Task GuardarCuentaAsync()
    {
        string? errorValidacion = Validacion.Cuenta(
            CuentaUsuario,
            CuentaPassword,
            passwordObligatoria: !ModoModificarCuenta);
        if (errorValidacion != null)
        {
            MostrarMensajeFormCuenta(errorValidacion, ColorAviso);
            return;
        }

        ResultadoOperacion resultado;

        if (ModoModificarCuenta && _cuentaEnEdicionId != null)
        {
            resultado = await _empleadosApiService.ModificarCuentaAsync(
                _cuentaEnEdicionId.Value,
                CuentaUsuario.Trim(),
                CuentaPassword,
                MapearAuthority(CuentaAuthority));
        }
        else
        {
            RegistroCuentaRequest peticion = new RegistroCuentaRequest
            {
                Username = CuentaUsuario.Trim(),
                Password = CuentaPassword,
                Authority = MapearAuthority(CuentaAuthority),
                EmpleadoId = Seleccionado?.Id
            };

            resultado = await _empleadosApiService.RegistrarCuentaAsync(peticion);
        }

        if (resultado.Correcto)
        {
            long? idSeleccionado = Seleccionado?.Id;

            MostrarFormCuenta = false;

            // Recargamos para reflejar el vínculo real empleado ↔ cuenta.
            await CargarEmpleadosAsync();

            if (idSeleccionado != null)
            {
                ReseleccionarPorId(idSeleccionado.Value);
            }

            await MostrarMensajeAsync(resultado.Mensaje, ColorCorrecto);
        }
        else
        {
            MostrarMensajeFormCuenta(resultado.Mensaje, ColorError);
        }
    }

    private static string ReverseAuthority(string? authority) => authority switch
    {
        "ROLE_OPERADOR" => "Operador",
        "ROLE_JEFE_SEGURIDAD" => "Jefe de seguridad",
        "ROLE_RRHH" => "RRHH",
        "ROLE_VIGILANTE" => "Vigilante",
        "ROLE_ADMIN" => "Administrador",
        _ => "Operador"
    };

    private void MostrarMensajeFormCuenta(string mensaje, IBrush color)
    {
        MensajeFormCuenta = mensaje;
        ColorMensajeFormCuenta = color;
        MensajeFormCuentaVisible = true;
    }

    private static string MapearAuthority(string display)
    {
        return display switch
        {
            "Operador" => "ROLE_OPERADOR",
            "Jefe de seguridad" => "ROLE_JEFE_SEGURIDAD",
            "RRHH" => "ROLE_RRHH",
            "Vigilante" => "ROLE_VIGILANTE",
            "Administrador" => "ROLE_ADMIN",
            _ => "ROLE_OPERADOR"
        };
    }
}
