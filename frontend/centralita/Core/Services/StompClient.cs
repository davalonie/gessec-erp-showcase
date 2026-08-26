using System;
using System.Threading;
using System.Threading.Tasks;
using Centralita.ApiClient;

namespace centralita.Core.Services;

/// <summary>Adaptador Avalonia del transporte STOMP compartido y acotado a la sesión Desktop.</summary>
public sealed class StompClient(AlarmRealtimeClient transport) : IDisposable
{
    private CancellationTokenSource? _consumerCancellation;private Task? _consumer;private bool _disposed;
    public event Action<string>? MensajeRecibido;public event Action<bool>? ConexionCambiada;public event Action<string>? EstadoCambiado;
    public void Iniciar(){ObjectDisposedException.ThrowIf(_disposed,this);if(_consumer is not null)return;_consumerCancellation=new();transport.Start();_consumer=Task.Run(()=>ConsumeAsync(_consumerCancellation.Token));}
    public async Task DetenerAsync(){_consumerCancellation?.Cancel();await transport.StopAsync();if(_consumer is not null)try{await _consumer;}catch(OperationCanceledException){} _consumer=null;_consumerCancellation?.Dispose();_consumerCancellation=null;}
    private async Task ConsumeAsync(CancellationToken ct)
    {
        await foreach(AlarmRealtimeNotification item in transport.ReadAllAsync(ct))
        {
            switch(item.State){case RealtimeConnectionState.Connected:ConexionCambiada?.Invoke(true);EstadoCambiado?.Invoke("WebSocket activo");break;case RealtimeConnectionState.Connecting:ConexionCambiada?.Invoke(false);EstadoCambiado?.Invoke(item.Detail??"WebSocket conectando...");break;case RealtimeConnectionState.Disconnected:ConexionCambiada?.Invoke(false);EstadoCambiado?.Invoke($"WebSocket sin conexión ({PhaseName(item.Phase)}): {item.Detail??"error desconocido"} · reintentando");break;case RealtimeConnectionState.Unauthorized:ConexionCambiada?.Invoke(false);EstadoCambiado?.Invoke(item.Detail??"Sesión WebSocket caducada");break;case RealtimeConnectionState.Stopped:ConexionCambiada?.Invoke(false);break;}
            if(item.Body is not null)MensajeRecibido?.Invoke(item.Body);
        }
    }

    private static string PhaseName(RealtimeConnectionPhase? phase)=>phase switch{RealtimeConnectionPhase.Ticket=>"ticket",RealtimeConnectionPhase.WebSocket=>"upgrade",RealtimeConnectionPhase.StompConnect=>"STOMP",RealtimeConnectionPhase.Subscription=>"suscripción",RealtimeConnectionPhase.Heartbeat=>"heartbeat",RealtimeConnectionPhase.Receiving=>"recepción",_=>"tiempo real"};
    public void Dispose(){if(_disposed)return;_disposed=true;DetenerAsync().GetAwaiter().GetResult();GC.SuppressFinalize(this);}
}
