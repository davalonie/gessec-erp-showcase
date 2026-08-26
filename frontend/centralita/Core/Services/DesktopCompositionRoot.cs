using System;
using System.Diagnostics.CodeAnalysis;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using centralita.Modules.Autenticacion.Services;
using centralita.Modules.Autenticacion.ViewModels;
using centralita.Modules.Vehiculos.Services;
using centralita.Modules.Vehiculos.ViewModels;
using centralita.Modules.Residentes.Services;
using centralita.Modules.Residentes.ViewModels;
using centralita.Modules.Urbanizaciones.Services;
using centralita.Modules.Urbanizaciones.ViewModels;
using centralita.Modules.Empleados.Services;
using centralita.Modules.Empleados.ViewModels;
using centralita.Modules.Llamadas.Services;
using centralita.Modules.Llamadas.ViewModels;
using centralita.Modules.Incidencias.Services;
using centralita.Modules.Incidencias.ViewModels;
using centralita.Modules.Patrullas.Services;
using centralita.Modules.Patrullas.ViewModels;
using centralita.Modules.Cuadrante.Services;
using centralita.Modules.Cuadrante.ViewModels;
using centralita.Modules.Activaciones.Services;
using centralita.Modules.Activaciones.ViewModels;
using centralita.Modules.Informes.Services;
using centralita.Modules.Informes.ViewModels;
using centralita.Modules.CentroOperativo.Services;
using centralita.Modules.CentroOperativo.ViewModels;
using centralita.Services;
using centralita.Shell.ViewModels;
using Centralita.ApiClient;
using centralita.ViewModels;
using centralita.Core.Auth;
using centralita.Shell.Services;

namespace centralita.Core.Services;

public static class DesktopCompositionRoot
{
    private static ServiceProvider? _provider;

    public static void Initialize()
    {
        if (_provider is not null) return;

        ServiceCollection services = new();
        services.AddSingleton<HttpClient>();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IApplicationClock, ApplicationClock>();
        services.AddSingleton<DesktopApiContext>();
        services.AddSingleton<ISessionCoordinator, DesktopSessionCoordinator>();
        services.AddSingleton<IApiUnauthorizedHandler>(provider=>(DesktopSessionCoordinator)provider.GetRequiredService<ISessionCoordinator>());
        services.AddSingleton<IAccessTokenProvider>(provider => provider.GetRequiredService<DesktopApiContext>());
        services.AddSingleton<IBackendEndpointProvider>(provider => provider.GetRequiredService<DesktopApiContext>());
        services.AddTransient<IApiRequestSender, ApiRequestSender>();
        services.AddTransient<AuthApiClient>();
        services.AddTransient<VehiculosApiClient>();
        services.AddTransient<ResidentesApiClient>();
        services.AddTransient<UrbanizacionesApiClient>();
        services.AddTransient<EmpleadosApiClient>();
        services.AddTransient<LlamadasApiClient>();
        services.AddTransient<IncidenciasApiClient>();
        services.AddTransient<PatrullasApiClient>();
        services.AddTransient<ActivacionesApiClient>();
        services.AddTransient<InformesApiClient>();
        services.AddTransient<AlarmasApiClient>();
        services.AddTransient<CentroOperativoApiClient>();
        services.AddTransient<WebSocketTicketApiClient>();
        services.AddTransient<AlarmRealtimeClient>();
        services.AddScoped<IViewModelFactory, ViewModelFactory>();
        services.AddSingleton<EstadoSaludService>();
        services.AddScoped<INavigationBus, NavegacionBus>();
        services.AddScoped<IAlarmEventBus, AlarmaActivaBus>();
        services.AddTransient<AuthApiService>();
        services.AddTransient<VehiculosApiService>();
        services.AddTransient<ResidentesApiService>();
        services.AddTransient<UrbanizacionesApiService>();
        services.AddTransient<EmpleadosApiService>();
        services.AddTransient<LlamadasApiService>();
        services.AddTransient<IncidenciasApiService>();
        services.AddTransient<PatrullasApiService>();
        services.AddTransient<CuadranteApiService>();
        services.AddTransient<ActivacionesApiService>();
        services.AddTransient<InformesApiService>();
        services.AddTransient<ApiService>();
        services.AddTransient<CentroOperativoApiService>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<VehiculosViewModel>();
        services.AddTransient<ResidentesViewModel>();
        services.AddTransient<UrbanizacionesViewModel>();
        services.AddTransient<EmpleadosViewModel>();
        services.AddTransient<LlamadasViewModel>();
        services.AddTransient<IncidenciasViewModel>();
        services.AddTransient<PatrullasViewModel>();
        services.AddTransient<CuadranteViewModel>();
        services.AddTransient<ActivacionesViewModel>();
        services.AddTransient<InformesViewModel>();
        services.AddTransient<AlarmasViewModel>();
        services.AddTransient<CentroOperativoViewModel>();
        services.AddTransient<MainWindowViewModel>();
        _provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        });
    }

    public static T GetRequiredService<T>() where T : notnull =>
        (_provider ?? throw new InvalidOperationException("El composition root no está inicializado."))
        .GetRequiredService<T>();

    [SuppressMessage("Reliability", "CA2000:Dispose objects before losing scope",
        Justification = "DesktopSessionScope recibe y libera explícitamente la propiedad del IServiceScope.")]
    public static DesktopSessionScope CreateSessionScope()
    {
        ServiceProvider provider = _provider ??
            throw new InvalidOperationException("El composition root no está inicializado.");
        return new DesktopSessionScope(provider.CreateScope());
    }

    private sealed class ViewModelFactory(IServiceProvider services) : IViewModelFactory
    {
        public T Create<T>() where T : class => ActivatorUtilities.CreateInstance<T>(services);
    }
}

public sealed class DesktopSessionScope : IDisposable, IAsyncDisposable
{
    private readonly IServiceScope _scope;
    private int _disposed;

    public DesktopSessionScope(IServiceScope scope) => _scope = scope;

    public T GetRequiredService<T>() where T : notnull =>
        _scope.ServiceProvider.GetRequiredService<T>();

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        if (_scope is IAsyncDisposable asyncScope)
            asyncScope.DisposeAsync().AsTask().GetAwaiter().GetResult();
        else
            _scope.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        if (_scope is IAsyncDisposable asyncScope)
            await asyncScope.DisposeAsync();
        else
            _scope.Dispose();
    }
}
