using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using centralita.Core.Services;
using centralita.Shell.Views;

namespace centralita;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        ConfiguracionData preferencias = ConfiguracionApp.Cargar();
        AppearanceService.Aplicar(preferencias);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // La app solo se cierra cuando no queda ninguna ventana abierta, de
            // modo que el paso login -> principal (y el logout) no la apagan.
            desktop.ShutdownMode = Avalonia.Controls.ShutdownMode.OnLastWindowClose;

            // Primer arranque: si aún no se ha configurado la cadena de conexión,
            // mostramos el formulario de configuración inicial; si no, la pantalla
            // de acceso (tras el login se abre la ventana principal).
            bool configurado = preferencias.Configurado;
            desktop.MainWindow = configurado
                ? new LoginWindow(DesktopCompositionRoot.GetRequiredService<Modules.Autenticacion.ViewModels.LoginViewModel>())
                : new ConfiguracionInicialWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
