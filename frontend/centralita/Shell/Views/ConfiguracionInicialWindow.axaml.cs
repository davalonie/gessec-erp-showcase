using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using centralita.Core.Services;

namespace centralita.Shell.Views;

public partial class ConfiguracionInicialWindow : Window
{
    private readonly bool _cerrarAlGuardar;

    public ConfiguracionInicialWindow() : this(false)
    {
    }

    public ConfiguracionInicialWindow(bool cerrarAlGuardar)
    {
        _cerrarAlGuardar = cerrarAlGuardar;
        InitializeComponent();

        if (_cerrarAlGuardar)
        {
            Title = "GesSec · Configuración de conexión";
            TituloConfiguracionTexto.Text = "Configuración de conexión";
            ContinuarBtn.Content = "Guardar conexión";
        }

        ConfiguracionData cfg = ConfiguracionApp.Cargar();
        ApiUrlBox.Text = string.IsNullOrWhiteSpace(cfg.ApiUrl) ? ConfiguracionApp.DefaultApiUrl : cfg.ApiUrl;
        WsUrlBox.Text = string.IsNullOrWhiteSpace(cfg.WebSocketUrl) ? "ws://localhost:8080/ws/websocket" : cfg.WebSocketUrl;
    }

    private void Continuar(object? sender, RoutedEventArgs e)
    {
        string api = (ApiUrlBox.Text ?? string.Empty).Trim();
        string ws = (WsUrlBox.Text ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(api) || string.IsNullOrWhiteSpace(ws))
        {
            MostrarError("Indica la dirección de la API REST y del WebSocket.");
            return;
        }

        if (!api.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !api.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            MostrarError("La API REST debe empezar por http:// o https://");
            return;
        }

        if (!ws.StartsWith("ws://", StringComparison.OrdinalIgnoreCase) &&
            !ws.StartsWith("wss://", StringComparison.OrdinalIgnoreCase))
        {
            MostrarError("El WebSocket debe empezar por ws:// o wss://");
            return;
        }

        ConfiguracionData cfg = ConfiguracionApp.Cargar();
        cfg.ApiUrl = api;
        cfg.WebSocketUrl = ws;
        cfg.Configurado = true;
        ConfiguracionApp.Guardar(cfg);

        ConfiguracionApp.NotificarCambioConexion(cfg);

        if (_cerrarAlGuardar)
        {
            Close(true);
            return;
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

    private void MostrarError(string mensaje)
    {
        MensajeErrorTexto.Text = mensaje;
        MensajeError.IsVisible = true;
    }
}
