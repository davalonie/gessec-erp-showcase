using Avalonia;
using Avalonia.ReactiveUI;
using System;
using centralita.Core.Services;

namespace centralita;

internal sealed class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        DesktopCompositionRoot.Initialize();
        TelemetryApp.Initialize();
        BuildAvaloniaApp()
            .StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace()
            .UseReactiveUI();
    }
}
