using centralita.Web.Components;
using centralita.Web.Auth;
using Centralita.ApiClient;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Server.Circuits;
using centralita.Web.Reports;
using centralita.Web.Realtime;
using centralita.Web.Health;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Hosting.StaticWebAssets;
using centralita.Web.Localization;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
// `dotnet run --no-launch-profile` uses Production but runs from build output,
// not from a published directory. Load its build manifest so framework assets
// retain their package content roots during local smoke tests.
StaticWebAssetsLoader.UseStaticWebAssets(builder.Environment, builder.Configuration);
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton(TimeProvider.System);
// La centralita opera siempre con hora civil de Madrid. No se toma la zona del
// host ni de variables de IIS para evitar mostrar UTC en producción.
builder.Services.AddSingleton(BusinessTimeZone.Madrid);
builder.Services.AddSingleton<InMemoryTicketStore>();
builder.Services.AddSingleton<ITicketStore>(provider => provider.GetRequiredService<InMemoryTicketStore>());
builder.Services.AddSingleton<WebSessionRegistry>();
builder.Services.AddSingleton<RealtimeLeaseRegistry>();
builder.Services.AddSingleton<IBackendEndpointProvider, FixedBackendEndpointProvider>();
builder.Services.AddScoped<WebAccessTokenProvider>();
builder.Services.AddScoped<IAccessTokenProvider>(provider => provider.GetRequiredService<WebAccessTokenProvider>());
builder.Services.AddScoped<CircuitHandler, SessionCircuitHandler>();
builder.Services.AddHttpClient("backend");
builder.Services.AddHttpClient("backend-health");
builder.Services.AddHealthChecks().AddCheck<BackendReadinessHealthCheck>("backend", tags: ["ready"]);
builder.Services.AddScoped<IApiRequestSender>(provider => new ApiRequestSender(
    provider.GetRequiredService<IHttpClientFactory>().CreateClient("backend"),
    provider.GetRequiredService<IBackendEndpointProvider>(),
    provider.GetRequiredService<IAccessTokenProvider>(), null));
builder.Services.AddScoped<AuthApiClient>();
builder.Services.AddScoped<VehiculosApiClient>();
builder.Services.AddScoped<ResidentesApiClient>();
builder.Services.AddScoped<UrbanizacionesApiClient>();
builder.Services.AddScoped<EmpleadosApiClient>();
builder.Services.AddScoped<LlamadasApiClient>();
builder.Services.AddScoped<IncidenciasApiClient>();
builder.Services.AddScoped<PatrullasApiClient>();
builder.Services.AddScoped<ActivacionesApiClient>();
builder.Services.AddScoped<InformesApiClient>();
builder.Services.AddScoped<AlarmasApiClient>();
builder.Services.AddScoped<CentroOperativoApiClient>();
builder.Services.AddScoped<WebSocketTicketApiClient>();
builder.Services.AddScoped<AlarmRealtimeClient>();
builder.Services.AddScoped<RealtimeLeaseService>();
builder.Services.AddScoped<WebRealtimeService>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.Cookie.Name = "__Host-centralita";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.Path = "/";
    options.SlidingExpiration = false;
    options.LoginPath = "/login";
    options.AccessDeniedPath = "/login?error=forbidden";
});
builder.Services.AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
    .Configure<ITicketStore>((options, store) => options.SessionStore = store);
builder.Services.AddAuthorizationBuilder().AddPolicy("Centralita", policy => policy
    .RequireAuthenticatedUser().RequireRole(
        AuthConstants.AdminRole,
        AuthConstants.OperatorRole,
        AuthConstants.SecurityChiefRole,
        AuthConstants.DemoRole)
    .RequireAssertion(context => !context.User.HasClaim(AuthConstants.MustChangePasswordClaim, "true")));

WebApplication app = builder.Build();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.Use(async (context, next) =>
{
    context.Response.Headers.ContentSecurityPolicy = "default-src 'self'; object-src 'none'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'";
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    await next();
});
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapHealthChecks("/health/live",new HealthCheckOptions{Predicate=_=>false});
app.MapHealthChecks("/health/ready",new HealthCheckOptions{Predicate=check=>check.Tags.Contains("ready")});
app.MapWebMetrics();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.MapCentralitaAuth();
app.MapReportDownloads();
app.Run();
