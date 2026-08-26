namespace centralita.Web.Realtime;

using centralita.Web.Auth;

public sealed class RealtimeLeaseRegistry
{
    private readonly object _gate=new();private readonly Dictionary<string,Lease> _leases=[];
    public int Count{get{lock(_gate)return _leases.Count;}}
    public Lease Acquire(string sessionId,string circuitId)
    {
        Lease next=new(this,sessionId,circuitId);Lease? previous;
        lock(_gate){previous=_leases.GetValueOrDefault(sessionId);_leases[sessionId]=next;}
        previous?.Lose();return next;
    }
    private void Release(Lease lease){lock(_gate){if(_leases.GetValueOrDefault(lease.SessionId)==lease)_leases.Remove(lease.SessionId);}}
    public sealed class Lease : IDisposable
    {
        private readonly RealtimeLeaseRegistry _owner;private readonly CancellationTokenSource _lost=new();private int _disposed;
        internal Lease(RealtimeLeaseRegistry owner,string sessionId,string circuitId){_owner=owner;SessionId=sessionId;CircuitId=circuitId;}
        public string SessionId{get;}public string CircuitId{get;}public CancellationToken Lost=>_lost.Token;
        internal void Lose(){if(!_lost.IsCancellationRequested)_lost.Cancel();}
        public void Dispose(){if(Interlocked.Exchange(ref _disposed,1)!=0)return;_owner.Release(this);_lost.Cancel();_lost.Dispose();}
    }
}

public sealed class RealtimeLeaseService(WebAccessTokenProvider session,RealtimeLeaseRegistry registry)
{
    public RealtimeLeaseRegistry.Lease? Acquire()=>string.IsNullOrWhiteSpace(session.SessionId)||string.IsNullOrWhiteSpace(session.CircuitId)?null:registry.Acquire(session.SessionId,session.CircuitId);
}
