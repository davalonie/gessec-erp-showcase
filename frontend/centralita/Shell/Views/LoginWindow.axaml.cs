using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using centralita.Core.Services;
using centralita.Modules.Autenticacion.ViewModels;
using centralita.Shell.ViewModels;

namespace centralita.Shell.Views;

public partial class LoginWindow : Window
{
    public LoginWindow() : this(
        DesktopCompositionRoot.GetRequiredService<LoginViewModel>())
    {
    }

    public LoginWindow(LoginViewModel viewModel)
    {
        InitializeComponent();

        viewModel.LoginCorrecto += AbrirVentanaPrincipal;
        DataContext = viewModel;

        Opened += (_, _) => RestaurarPosicion();
        Closing += (_, _) => GuardarPosicion();
    }

    private void AbrirVentanaPrincipal()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            MainWindow principal = new MainWindow(DesktopCompositionRoot.CreateSessionScope());

            // Reasignamos la ventana principal ANTES de cerrar el login para que
            // el cierre de esta ventana no apague la aplicación.
            desktop.MainWindow = principal;
            principal.Show();

            Close();
        }
    }

    private async void AbrirConfiguracionConexion(object? sender, RoutedEventArgs e)
    {
        ConfiguracionInicialWindow configuracion = new ConfiguracionInicialWindow(cerrarAlGuardar: true);
        await configuracion.ShowDialog<bool>(this);
    }

    private void RestaurarPosicion()
    {
        ConfiguracionData cfg = ConfiguracionApp.Cargar();

        if (cfg.LoginX.HasValue && cfg.LoginY.HasValue)
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Position = new PixelPoint(cfg.LoginX.Value, cfg.LoginY.Value);
        }
    }

    private void GuardarPosicion()
    {
        try
        {
            ConfiguracionData cfg = ConfiguracionApp.Cargar();
            cfg.LoginX = Position.X;
            cfg.LoginY = Position.Y;
            ConfiguracionApp.Guardar(cfg);
        }
        catch
        {
            // preferencias no críticas
        }
    }
}
