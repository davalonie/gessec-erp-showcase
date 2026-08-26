using System.Net.WebSockets;
using System.Text;
using System.Threading.Channels;
using Centralita.ApiClient.Realtime;

namespace Centralita.ApiClient;

public enum RealtimeConnectionState { Connecting, Connected, Disconnected, Unauthorized, Stopped }
public enum RealtimeConnectionPhase { Ticket, WebSocket, StompConnect, Subscription, Heartbeat, Receiving }
public sealed record AlarmRealtimeNotification(
    RealtimeConnectionState State,
    string? Body = null,
    RealtimeConnectionPhase? Phase = null,
    string? Detail = null);

/// <summary>Conexión STOMP acotada a un scope de usuario. REST sigue siendo la fuente autoritativa.</summary>
public sealed class AlarmRealtimeClient(WebSocketTicketApiClient tickets, IBackendEndpointProvider endpoint, TimeProvider timeProvider) : IAsyncDisposable
{
    private static readonly TimeSpan StompResponseTimeout = TimeSpan.FromSeconds(10);
    private readonly Channel<AlarmRealtimeNotification> _events = Channel.CreateBounded<AlarmRealtimeNotification>(new BoundedChannelOptions(128) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true, SingleWriter = true });
    private CancellationTokenSource? _lifetime;
    private Task? _loop;
    private ClientWebSocket? _socket;

    public IAsyncEnumerable<AlarmRealtimeNotification> ReadAllAsync(CancellationToken ct = default) => _events.Reader.ReadAllAsync(ct);

    public void Start()
    {
        if (_loop is not null) return;
        _lifetime = CancellationTokenSource.CreateLinkedTokenSource(endpoint.SessionCancellation);
        _loop = Task.Run(() => RunAsync(_lifetime.Token));
    }

    public async Task StopAsync()
    {
        if (_lifetime is null) return;
        _lifetime.Cancel();
        if (_socket is { State: WebSocketState.Open })
        {
            try
            {
                using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(2));
                await _socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "logout", timeout.Token);
            }
            catch { }
        }
        if (_loop is not null) try { await _loop; } catch (OperationCanceledException) { }
        _socket?.Dispose();
        _socket = null;
        _loop = null;
        _lifetime.Dispose();
        _lifetime = null;
        _events.Writer.TryWrite(new(RealtimeConnectionState.Stopped));
    }

    private async Task RunAsync(CancellationToken ct)
    {
        int attempt = 0;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await ConnectAsync(ct);
                attempt = 0;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
            catch (ApiException ex) when ((int)ex.Problem.Status == 401)
            {
                _events.Writer.TryWrite(new(RealtimeConnectionState.Unauthorized, Phase: RealtimeConnectionPhase.Ticket, Detail: "El ticket de tiempo real no está autorizado."));
                break;
            }
            catch (RealtimeConnectionException ex)
            {
                attempt++;
                _events.Writer.TryWrite(new(RealtimeConnectionState.Disconnected, Phase: ex.Phase, Detail: ex.SafeMessage));
            }
            catch (Exception ex)
            {
                attempt++;
                _events.Writer.TryWrite(new(RealtimeConnectionState.Disconnected, Phase: RealtimeConnectionPhase.Receiving, Detail: SafeMessage(ex)));
            }
            if (ct.IsCancellationRequested) break;
            double baseSeconds = Math.Min(30, Math.Pow(2, Math.Min(5, Math.Max(1, attempt))));
            double jitter = 0.75 + Random.Shared.NextDouble() * 0.5;
            await Task.Delay(TimeSpan.FromSeconds(baseSeconds * jitter), timeProvider, ct);
        }
    }

    private async Task ConnectAsync(CancellationToken ct)
    {
        NotifyConnecting(RealtimeConnectionPhase.Ticket, "Solicitando acceso al canal en tiempo real…");
        string ticket;
        try { ticket = await tickets.CreateAsync(ct); }
        catch (ApiException) { throw; }
        catch (Exception ex) { throw Failure(RealtimeConnectionPhase.Ticket, ex); }

        using ClientWebSocket socket = new();
        _socket = socket;
        NotifyConnecting(RealtimeConnectionPhase.WebSocket, "Abriendo conexión WebSocket…");
        try { await socket.ConnectAsync(WebSocketUri(endpoint.BaseUri), ct); }
        catch (Exception ex) { throw Failure(RealtimeConnectionPhase.WebSocket, ex); }

        NotifyConnecting(RealtimeConnectionPhase.StompConnect, "Negociando la sesión STOMP…");
        StompFrameParser parser = new();
        Queue<StompFrame> pending = [];
        try
        {
            await SendAsync(socket, $"CONNECT\naccept-version:1.2\nheart-beat:10000,10000\nticket:{ticket}\n\n\0", ct);
            StompFrame connected = await RunWithTimeoutAsync(
                token => ReadUntilAsync(socket, parser, pending, x => x.Command == "CONNECTED", token),
                StompResponseTimeout,
                timeProvider,
                "El servidor no confirmó la conexión STOMP a tiempo.",
                ct);
            ThrowIfError(connected);
        }
        catch (Exception ex) { throw Failure(RealtimeConnectionPhase.StompConnect, ex); }

        NotifyConnecting(RealtimeConnectionPhase.Subscription, "Suscribiendo los avisos de alarmas…");
        try
        {
            // El broker simple integrado de Spring no implementa RECEIPT para
            // SUBSCRIBE. Los rechazos posteriores llegan como frames ERROR.
            await SendAsync(socket, "SUBSCRIBE\nid:web-alarms\ndestination:/topic/alarmas\n\n\0", ct);
        }
        catch (Exception ex) { throw Failure(RealtimeConnectionPhase.Subscription, ex); }

        _events.Writer.TryWrite(new(RealtimeConnectionState.Connected));
        using CancellationTokenSource connection = CancellationTokenSource.CreateLinkedTokenSource(ct);
        Task heartbeat = HeartbeatAsync(socket, connection.Token);
        Task receiving = ReceiveMessagesAsync(socket, parser, pending, connection.Token);
        Task completed = await Task.WhenAny(heartbeat, receiving);
        connection.Cancel();
        try { await completed; }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            RealtimeConnectionPhase phase = completed == heartbeat ? RealtimeConnectionPhase.Heartbeat : RealtimeConnectionPhase.Receiving;
            throw Failure(phase, ex);
        }
        finally
        {
            try { await Task.WhenAll(heartbeat, receiving); } catch (OperationCanceledException) { } catch { }
            _socket = null;
        }
    }

    private async Task ReceiveMessagesAsync(ClientWebSocket socket, StompFrameParser parser, Queue<StompFrame> pending, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            StompFrame frame = await ReadUntilAsync(socket, parser, pending, _ => true, ct);
            ThrowIfError(frame);
            if (frame.Command == "MESSAGE") _events.Writer.TryWrite(new(RealtimeConnectionState.Connected, frame.Body));
        }
    }

    private void NotifyConnecting(RealtimeConnectionPhase phase, string detail) =>
        _events.Writer.TryWrite(new(RealtimeConnectionState.Connecting, Phase: phase, Detail: detail));

    private static RealtimeConnectionException Failure(RealtimeConnectionPhase phase, Exception exception) =>
        new(phase, SafeMessage(exception), exception);

    private static string SafeMessage(Exception exception) => exception switch
    {
        TimeoutException => exception.Message,
        WebSocketException webSocket => $"WebSocket: {webSocket.WebSocketErrorCode}.",
        InvalidDataException => exception.Message,
        HttpRequestException => "No se pudo contactar con el servicio de tiempo real.",
        _ => $"Error {exception.GetType().Name}."
    };

    private static async Task<StompFrame> ReadUntilAsync(ClientWebSocket socket, StompFrameParser parser, Queue<StompFrame> pending, Func<StompFrame, bool> match, CancellationToken ct)
    {
        byte[] buffer = new byte[8192];
        while (true)
        {
            int existing = pending.Count;
            for (int index = 0; index < existing; index++)
            {
                StompFrame queued = pending.Dequeue();
                if (match(queued) || queued.Command == "ERROR") return queued;
                pending.Enqueue(queued);
            }
            WebSocketReceiveResult result = await socket.ReceiveAsync(buffer, ct);
            if (result.MessageType == WebSocketMessageType.Close) throw new WebSocketException("El servidor cerró la conexión.");
            foreach (StompFrame frame in parser.Append(buffer.AsSpan(0, result.Count))) pending.Enqueue(frame);
        }
    }

    internal static async Task<T> RunWithTimeoutAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        TimeSpan timeout,
        TimeProvider timeProvider,
        string timeoutMessage,
        CancellationToken ct)
    {
        using CancellationTokenSource operationLifetime = CancellationTokenSource.CreateLinkedTokenSource(ct);
        Task<T> pending = operation(operationLifetime.Token);
        try
        {
            return await pending.WaitAsync(timeout, timeProvider, ct);
        }
        catch (TimeoutException)
        {
            operationLifetime.Cancel();
            throw new TimeoutException(timeoutMessage);
        }
    }

    private static async Task HeartbeatAsync(ClientWebSocket socket, CancellationToken ct)
    {
        using PeriodicTimer timer = new(TimeSpan.FromSeconds(10));
        while (await timer.WaitForNextTickAsync(ct)) await SendAsync(socket, "\n", ct);
    }

    private static Task SendAsync(ClientWebSocket socket, string value, CancellationToken ct) =>
        socket.SendAsync(Encoding.UTF8.GetBytes(value), WebSocketMessageType.Text, true, ct);

    private static void ThrowIfError(StompFrame frame)
    {
        if (frame.Command == "ERROR") throw new InvalidDataException("El servidor rechazó la conexión STOMP.");
    }

    private static Uri WebSocketUri(Uri api)
    {
        UriBuilder value = new(api) { Scheme = api.Scheme == Uri.UriSchemeHttps ? "wss" : "ws", Path = "/ws/websocket", Query = "" };
        return value.Uri;
    }

    public async ValueTask DisposeAsync() => await StopAsync();

    private sealed class RealtimeConnectionException(RealtimeConnectionPhase phase, string safeMessage, Exception innerException) : Exception(safeMessage, innerException)
    {
        public RealtimeConnectionPhase Phase { get; } = phase;
        public string SafeMessage { get; } = safeMessage;
    }
}
