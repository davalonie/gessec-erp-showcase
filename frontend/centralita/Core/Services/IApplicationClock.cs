using System;

namespace centralita.Core.Services;
public interface IApplicationClock{DateTimeOffset Now{get;}DateTime Today{get;}}
public sealed class ApplicationClock(TimeProvider timeProvider):IApplicationClock
{
    public DateTimeOffset Now{get{DateTimeOffset utc=timeProvider.GetUtcNow();try{return TimeZoneInfo.ConvertTime(utc,TimeZoneInfo.FindSystemTimeZoneById(ConfiguracionApp.Cargar().ZonaHoraria));}catch{return utc.ToLocalTime();}}}
    public DateTime Today=>Now.Date;
}
