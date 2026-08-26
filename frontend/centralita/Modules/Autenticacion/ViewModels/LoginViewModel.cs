using System;
using System.Threading.Tasks;
using System.Windows.Input;
using centralita.Core.Auth;
using centralita.Core.Services;
using centralita.Modules.Autenticacion.Services;
using centralita.ViewModels;

namespace centralita.Modules.Autenticacion.ViewModels;

public class LoginViewModel : ViewModelBase
{
    private readonly AuthApiService _authApiService;
    private readonly ISessionCoordinator _session;

    private string _usuario;
    private string _password = string.Empty;
    private string _mensajeError = string.Empty;
    private bool _mensajeErrorVisible;
    private bool _estaCargando;
    private bool _recordarUsuario = true;

    private bool _debeCambiarContrasena;
    private string _nuevaContrasena = string.Empty;
    private string _confirmarContrasena = string.Empty;

    public LoginViewModel(AuthApiService authApiService, ISessionCoordinator session)
    {
        _authApiService = authApiService;
        _session = session;
        _usuario = PreferenciasUsuario.CargarUltimoUsuario();

        IniciarSesionCommand = new AsyncRelayCommand(IniciarSesionAsync, PuedeIniciarSesion);
        CambiarContrasenaCommand = new AsyncRelayCommand(CambiarContrasenaAsync, PuedeCambiarContrasena);

        string? mensajeSesion = _session.ConsumePendingMessage();
        if (!string.IsNullOrWhiteSpace(mensajeSesion))
        {
            MostrarError(mensajeSesion);
        }
    }

    /// <summary>Se dispara cuando el login es correcto y el rol puede acceder.</summary>
    public event Action? LoginCorrecto;

    public ICommand IniciarSesionCommand { get; }

    public ICommand CambiarContrasenaCommand { get; }

    /// <summary>true cuando el usuario debe cambiar su contraseña antes de entrar.</summary>
    public bool DebeCambiarContrasena
    {
        get => _debeCambiarContrasena;
        set
        {
            if (SetProperty(ref _debeCambiarContrasena, value))
            {
                OnPropertyChanged(nameof(MostrarLogin));
            }
        }
    }

    public bool MostrarLogin => !DebeCambiarContrasena;

    public string NuevaContrasena
    {
        get => _nuevaContrasena;
        set { if (SetProperty(ref _nuevaContrasena, value)) RefrescarComando(); }
    }

    public string ConfirmarContrasena
    {
        get => _confirmarContrasena;
        set { if (SetProperty(ref _confirmarContrasena, value)) RefrescarComando(); }
    }

    public string Usuario
    {
        get => _usuario;
        set { if (SetProperty(ref _usuario, value)) RefrescarComando(); }
    }

    public string Password
    {
        get => _password;
        set { if (SetProperty(ref _password, value)) RefrescarComando(); }
    }

    public bool RecordarUsuario
    {
        get => _recordarUsuario;
        set => SetProperty(ref _recordarUsuario, value);
    }

    public string MensajeError
    {
        get => _mensajeError;
        set => SetProperty(ref _mensajeError, value);
    }

    public bool MensajeErrorVisible
    {
        get => _mensajeErrorVisible;
        set => SetProperty(ref _mensajeErrorVisible, value);
    }

    public bool EstaCargando
    {
        get => _estaCargando;
        set
        {
            if (SetProperty(ref _estaCargando, value))
            {
                OnPropertyChanged(nameof(NoEstaCargando));
                RefrescarComando();
            }
        }
    }

    public bool NoEstaCargando => !EstaCargando;

    private bool PuedeIniciarSesion()
    {
        return !EstaCargando
            && !string.IsNullOrWhiteSpace(Usuario)
            && !string.IsNullOrWhiteSpace(Password);
    }

    private async Task IniciarSesionAsync()
    {
        MensajeErrorVisible = false;
        EstaCargando = true;

        try
        {
            string usuario = Usuario.Trim();

            ResultadoLogin resultado = await _authApiService.LoginAsync(usuario, Password);

            RolUsuario rol = RolUsuarioExtensiones.DesdeClaim(JwtUtil.LeerRol(resultado.Token));

            if (!rol.PuedeAccederEscritorio())
            {
                MostrarError(rol == RolUsuario.Vigilante
                    ? "Los vigilantes acceden desde su app móvil, no desde la centralita."
                    : "Tu cuenta no tiene permiso para acceder a la centralita.");

                return;
            }

            _session.Start(resultado.Token, usuario, rol);

            PreferenciasUsuario.GuardarUltimoUsuario(RecordarUsuario ? usuario : string.Empty);

            if (resultado.CambiarContrasena)
            {
                // Primer acceso: obligamos a cambiar la contraseña antes de entrar.
                NuevaContrasena = string.Empty;
                ConfirmarContrasena = string.Empty;
                MensajeErrorVisible = false;
                DebeCambiarContrasena = true;
                return;
            }

            LoginCorrecto?.Invoke();
        }
        catch (AuthException ex)
        {
            MostrarError(ex.Message);
        }
        catch (Exception ex)
        {
            AppLog.Error("Inicio de sesión", ex);
            MostrarError("No se pudo conectar con el servidor. ¿Está el backend en marcha?");
        }
        finally
        {
            EstaCargando = false;
        }
    }

    private bool PuedeCambiarContrasena()
    {
        return !EstaCargando
            && !string.IsNullOrWhiteSpace(NuevaContrasena)
            && !string.IsNullOrWhiteSpace(ConfirmarContrasena);
    }

    private async Task CambiarContrasenaAsync()
    {
        if (NuevaContrasena.Length < 8 || NuevaContrasena.Length > 72)
        {
            MostrarError("La contraseña debe tener entre 8 y 72 caracteres.");
            return;
        }

        if (NuevaContrasena != ConfirmarContrasena)
        {
            MostrarError("Las contraseñas no coinciden.");
            return;
        }

        MensajeErrorVisible = false;
        EstaCargando = true;

        try
        {
            await _authApiService.CambiarContrasenaAsync(NuevaContrasena);
            LoginCorrecto?.Invoke();
        }
        catch (AuthException ex)
        {
            MostrarError(ex.Message);
        }
        catch (Exception ex)
        {
            AppLog.Error("Cambio obligatorio de contraseña", ex);
            MostrarError("No se pudo cambiar la contraseña. Inténtalo de nuevo.");
        }
        finally
        {
            EstaCargando = false;
        }
    }

    private void MostrarError(string mensaje)
    {
        MensajeError = mensaje;
        MensajeErrorVisible = true;
    }

    private void RefrescarComando()
    {
        (IniciarSesionCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (CambiarContrasenaCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
    }
}
