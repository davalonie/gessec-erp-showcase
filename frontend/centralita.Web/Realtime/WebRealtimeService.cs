using Centralita.ApiClient;

namespace centralita.Web.Realtime;

/// <summary>Mantiene una única conexión de tiempo real durante todo el circuito web autenticado.</summary>
public sealed class WebRealtimeService(
    AlarmRealtimeClient transport,
    RealtimeLeaseService leases) : IAsyncDisposable
{
    private readonly CancellationTokenSource _lifetime = new();
    private readonly HashSet<string> _seen = [];
    private RealtimeLeaseRegistry.Lease? _lease;
    private Task? _consumer;
    private int _started;

    public string Status { get; private set; } = "Conectando…";
    public bool AudioEnabled { get; private set; }
    public event Action? Changed;
    public event Action<string>? AlarmReceived;

    public void Start()
    {
        if (Interlocked.Exchange(ref _started, 1) != 0) return;
        _lease = leases.Acquire();
        if (_lease is null)
        {
            Status = "Sesión no disponible";
            Changed?.Invoke();
            return;
        }

        _lease.Lost.Register(() => _ = StopBecauseLeaseWasLostAsync());
        transport.Start();
        _consumer = Task.Run(() => ConsumeAsync(_lifetime.Token));
    }

    public void EnableAudio()
    {
        AudioEnabled = true;
        Changed?.Invoke();
    }

    private async Task StopBecauseLeaseWasLostAsync()
    {
        Status = "Centralita activa en otra pestaña";
        Changed?.Invoke();
        await transport.StopAsync();
    }

    private async Task ConsumeAsync(CancellationToken cancellationToken)
    {
        try
        {
            await foreach (AlarmRealtimeNotification item in transport.ReadAllAsync(cancellationToken))
            {
                if (_lease?.Lost.IsCancellationRequested == true) break;
                Status = item.State switch
                {
                    RealtimeConnectionState.Connected => "Activo",
                    RealtimeConnectionState.Connecting => item.Detail ?? "Conectando…",
                    RealtimeConnectionState.Disconnected => $"Sin conexión ({PhaseName(item.Phase)}): {item.Detail ?? "error desconocido"} Reintentando…",
                    RealtimeConnectionState.Unauthorized => item.Detail ?? "Sesión caducada",
                    _ => "Detenido"
                };
                Changed?.Invoke();
                if (item.State == RealtimeConnectionState.Connected && item.Body is not null && IsNew(item.Body))
                    AlarmReceived?.Invoke(item.Body);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
    }

    private bool IsNew(string body)
    {
        try
        {
            using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(body);
            string id = document.RootElement.TryGetProperty("id", out var value) ? value.ToString() : body;
            string state = document.RootElement.TryGetProperty("estadoActivacion", out var status) ? status.ToString() : string.Empty;
            if (_seen.Count > 512) _seen.Clear();
            return _seen.Add($"{id}:{state}");
        }
        catch { return _seen.Add(body); }
    }

    private static string PhaseName(RealtimeConnectionPhase? phase) => phase switch
    {
        RealtimeConnectionPhase.Ticket => "ticket",
        RealtimeConnectionPhase.WebSocket => "WebSocket",
        RealtimeConnectionPhase.StompConnect => "STOMP",
        RealtimeConnectionPhase.Subscription => "suscripción",
        RealtimeConnectionPhase.Heartbeat => "heartbeat",
        RealtimeConnectionPhase.Receiving => "recepción",
        _ => "tiempo real"
    };

    public async ValueTask DisposeAsync()
    {
        _lifetime.Cancel();
        _lease?.Dispose();
        await transport.StopAsync();
        if (_consumer is not null)
            try { await _consumer; } catch (OperationCanceledException) { }
        _lifetime.Dispose();
    }
}
