using System;
using centralita.Models;
namespace centralita.Core.Services;
public interface IAlarmEventBus{event Action<AlarmaActivaDto>? ActivacionRecibida;void Publicar(AlarmaActivaDto activacion);}
public sealed class AlarmaActivaBus:IAlarmEventBus{public event Action<AlarmaActivaDto>? ActivacionRecibida;public void Publicar(AlarmaActivaDto activacion)=>ActivacionRecibida?.Invoke(activacion);}
