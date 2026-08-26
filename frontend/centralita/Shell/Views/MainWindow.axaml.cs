using System;
using System.Net.Http;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Threading;
using centralita.Core.Auth;
using centralita.Core.Services;
using centralita.Modules.Autenticacion.Services;
using centralita.Shell.ViewModels;

namespace centralita.Shell.Views;

public partial class MainWindow : Window
{
    private readonly DesktopSessionScope _sessionScope;
    private bool _cerrandoSesion;
    private bool _limpiezaCierreEnCurso;
    private bool _cierrePreparado;
    private DateTime _ultimaActividad = DateTime.UtcNow;
    private readonly DispatcherTimer _temporizadorInactividad;

    public MainWindow() : this(DesktopCompositionRoot.CreateSessionScope()) { }

    public MainWindow(DesktopSessionScope sessionScope)
    {
        _sessionScope = sessionScope;
        InitializeComponent();
        DataContext = _sessionScope.GetRequiredService<MainWindowViewModel>();

        Opened += MainWindow_Opened;
        Closing += MainWindow_Closing;
        PointerMoved += RegistrarActividadPuntero;
        PointerPressed += RegistrarActividadPuntero;
        KeyDown += RegistrarActividadTeclado;
        _temporizadorInactividad = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
        _temporizadorInactividad.Tick += ComprobarInactividad;
        _temporizadorInactividad.Start();
    }

    private async void MainWindow_Opened(object? sender, EventArgs e)
    {
        await RestaurarVentanaAsync();

        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.Session.SessionExpired -= OnSesionCaducada;
            viewModel.Session.SessionExpired += OnSesionCaducada;
            viewModel.CerrarSesionSolicitada -= CerrarSesion;
            viewModel.CerrarSesionSolicitada += CerrarSesion;

            await viewModel.ComprobarEstadoSistemaAsync();

            // Conexión WebSocket/STOMP para avisos en tiempo real.
            viewModel.IniciarNotificaciones();

            // Carga los datos de la vista inicial (Centro operativo) sin tener que refrescar.
            await viewModel.CargarVistaInicialAsync();
        }
    }

    private async void MainWindow_Closing(object? sender, WindowClosingEventArgs e)
    {
        if (_cierrePreparado)
        {
            return;
        }

        // Avalonia ejecuta Closing en el hilo de interfaz. La limpieza incluye el
        // cierre asíncrono del WebSocket y nunca debe esperarse aquí de forma
        // síncrona, porque bloquearía las continuaciones y congelaría la ventana.
        e.Cancel = true;
        if (_limpiezaCierreEnCurso)
        {
            return;
        }

        _limpiezaCierreEnCurso = true;
        _temporizadorInactividad.Stop();
        _temporizadorInactividad.Tick -= ComprobarInactividad;
        PointerMoved -= RegistrarActividadPuntero;
        PointerPressed -= RegistrarActividadPuntero;
        KeyDown -= RegistrarActividadTeclado;
        GuardarVentana();

        try
        {
            if (DataContext is MainWindowViewModel viewModel)
            {
                viewModel.Session.SessionExpired -= OnSesionCaducada;
                viewModel.CerrarSesionSolicitada -= CerrarSesion;
                await viewModel.DetenerNotificacionesAsync();
            }

            await _sessionScope.DisposeAsync();
        }
        catch (Exception ex)
        {
            // Un fallo durante la limpieza no debe impedir que el usuario cierre
            // la aplicación. Se registra para poder diagnosticarlo posteriormente.
            AppLog.Error("Cierre de la aplicación", ex);
        }
        finally
        {
            _cierrePreparado = true;
            Close();
        }
    }

    private void RegistrarActividadPuntero(object? sender, PointerEventArgs e) =>
        _ultimaActividad = DateTime.UtcNow;

    private void RegistrarActividadTeclado(object? sender, KeyEventArgs e) =>
        _ultimaActividad = DateTime.UtcNow;

    private void ComprobarInactividad(object? sender, EventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel || !viewModel.Session.IsAuthenticated) return;

        ConfiguracionData configuracion = ConfiguracionApp.Cargar();
        if (!int.TryParse(configuracion.MinutosBloqueoInactividad, out int minutos) || minutos < 1)
        {
            return;
        }

        if (DateTime.UtcNow - _ultimaActividad >= TimeSpan.FromMinutes(Math.Min(minutos, 480)))
        {
            _temporizadorInactividad.Stop();
            viewModel.Session.Expire("La sesión se ha bloqueado por inactividad.");
        }
    }

    private async void CerrarSesion()
    {
        await CerrarSesionAsync(invalidarEnServidor: true);
    }

    private void OnSesionCaducada()
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(async () =>
            await CerrarSesionAsync(invalidarEnServidor: false));
    }

    private async Task CerrarSesionAsync(bool invalidarEnServidor)
    {
        if (_cerrandoSesion)
        {
            return;
        }

        _cerrandoSesion = true;
        GuardarVentana();

        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.DetenerNotificacionesAsync();
        }

        try
        {
            if (invalidarEnServidor)
            {
                // Debe ejecutarse antes del cierre local, porque el backend necesita
                // el Bearer token para identificar e invalidar la sesión del usuario.
                if (DataContext is MainWindowViewModel main) await main.LogoutRemoteAsync();
            }
        }
        catch (HttpRequestException ex)
        {
            AppLog.Error("Cierre remoto de sesión", ex);
            // Si el servidor no está disponible, el usuario debe poder salir de
            // la aplicación igualmente. El token local se elimina en el finally.
        }
        catch (AuthException ex)
        {
            AppLog.Error("Cierre remoto de sesión", ex);
            // Un error remoto tampoco debe dejar abierta la sesión en el equipo.
        }
        finally
        {
            if (DataContext is MainWindowViewModel main && main.Session.IsAuthenticated)
            {
                main.Session.Close();
            }
        }

        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            LoginWindow login = new LoginWindow(
                DesktopCompositionRoot.GetRequiredService<Modules.Autenticacion.ViewModels.LoginViewModel>());

            desktop.MainWindow = login;
            login.Show();

            Close();
        }
    }

    /// <summary>Restaura tamaño/posición guardados; si no hay, maximiza (primer arranque).</summary>
    private async Task RestaurarVentanaAsync()
    {
        await Task.Delay(250);

        ConfiguracionData cfg = ConfiguracionApp.Cargar();

        if (cfg.VentanaAncho is > 0 && cfg.VentanaAlto is > 0 && cfg.VentanaX.HasValue && cfg.VentanaY.HasValue)
        {
            WindowState = WindowState.Normal;
            Position = new PixelPoint(cfg.VentanaX.Value, cfg.VentanaY.Value);
            Width = cfg.VentanaAncho.Value;
            Height = cfg.VentanaAlto.Value;

            if (cfg.VentanaMaximizada)
            {
                WindowState = WindowState.Maximized;
            }
        }
        else
        {
            MaximizarManual();
        }
    }

    private void MaximizarManual()
    {
        var screen = Screens.ScreenFromWindow(this);

        if (screen == null)
        {
            return;
        }

        var area = screen.WorkingArea;
        var escala = screen.Scaling;

        WindowState = WindowState.Normal;

        Position = area.Position;
        Width = area.Width / escala;
        Height = area.Height / escala;
    }

    private void GuardarVentana()
    {
        try
        {
            ConfiguracionData cfg = ConfiguracionApp.Cargar();

            cfg.VentanaMaximizada = WindowState == WindowState.Maximized;
            cfg.VentanaAncho = Width;
            cfg.VentanaAlto = Height;
            cfg.VentanaX = Position.X;
            cfg.VentanaY = Position.Y;

            ConfiguracionApp.Guardar(cfg);
        }
        catch
        {
            // preferencias no críticas
        }
    }
}
