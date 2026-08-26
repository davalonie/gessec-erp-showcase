using System.Security.Cryptography;
using System.Text;
using centralita.Web.Auth;
using centralita.Web.Realtime;

namespace centralita.Web.Health;
public static class MetricsEndpoints
{
    public static void MapWebMetrics(this WebApplication app)=>app.MapGet("/metrics",(HttpContext context,IConfiguration configuration,WebSessionRegistry sessions,InMemoryTicketStore tickets,RealtimeLeaseRegistry leases)=>
    {
        string expected=configuration["Metrics:Token"]??string.Empty;string supplied=context.Request.Headers.Authorization.ToString();if(supplied.StartsWith("Bearer ",StringComparison.OrdinalIgnoreCase))supplied=supplied[7..];
        if(string.IsNullOrWhiteSpace(expected)||!Equal(expected,supplied))return Results.Unauthorized();
        string body=$"# HELP centralita_web_sessions Active server-side web sessions\n# TYPE centralita_web_sessions gauge\ncentralita_web_sessions {sessions.Count}\n# HELP centralita_web_tickets Active opaque cookie tickets\n# TYPE centralita_web_tickets gauge\ncentralita_web_tickets {tickets.Count}\n# HELP centralita_web_realtime_leases Active real-time tab leases\n# TYPE centralita_web_realtime_leases gauge\ncentralita_web_realtime_leases {leases.Count}\n";
        return Results.Text(body,"text/plain; version=0.0.4",Encoding.UTF8);
    });
    private static bool Equal(string expected,string supplied){byte[] left=Encoding.UTF8.GetBytes(expected),right=Encoding.UTF8.GetBytes(supplied);return left.Length==right.Length&&CryptographicOperations.FixedTimeEquals(left,right);}
}
