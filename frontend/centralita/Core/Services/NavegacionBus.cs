using System;

namespace centralita.Core.Services;

public interface INavigationBus
{
    event Action<long>? IncidenciaPorEventoSolicitada;event Action<long>? IncidenciaSolicitada;event Action<long>? ActivacionSolicitada;event Action<long>? PatrullaSolicitada;event Action<long>? LlamadaSolicitada;
    void PedirIncidenciaPorEvento(long id);void PedirIncidencia(long id);void PedirActivacion(long id);void PedirPatrulla(long id);void PedirLlamada(long id);
}
public sealed class NavegacionBus : INavigationBus
{
    public event Action<long>? IncidenciaPorEventoSolicitada;public event Action<long>? IncidenciaSolicitada;public event Action<long>? ActivacionSolicitada;public event Action<long>? PatrullaSolicitada;public event Action<long>? LlamadaSolicitada;
    public void PedirIncidenciaPorEvento(long id)=>IncidenciaPorEventoSolicitada?.Invoke(id);public void PedirIncidencia(long id)=>IncidenciaSolicitada?.Invoke(id);public void PedirActivacion(long id)=>ActivacionSolicitada?.Invoke(id);public void PedirPatrulla(long id)=>PatrullaSolicitada?.Invoke(id);public void PedirLlamada(long id)=>LlamadaSolicitada?.Invoke(id);
}
