using System.Text;
using System.Text.Json;

namespace centralita.Web.Auth;

public static class JwtPayloadReader
{
    public static JwtPayload Read(string token)
    {
        string[] parts = token.Split('.');
        if (parts.Length != 3) throw new InvalidOperationException("El backend devolvió un JWT no válido.");
        string encoded = parts[1].Replace('-', '+').Replace('_', '/');
        encoded = encoded.PadRight(encoded.Length + (4 - encoded.Length % 4) % 4, '=');
        using JsonDocument document = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(encoded)));
        JsonElement root = document.RootElement;
        string subject = root.GetProperty("sub").GetString() ?? throw new InvalidOperationException("JWT sin usuario.");
        string role = root.GetProperty("rol").GetString() ?? throw new InvalidOperationException("JWT sin rol.");
        long exp = root.GetProperty("exp").GetInt64();
        return new JwtPayload(subject, role, DateTimeOffset.FromUnixTimeSeconds(exp));
    }
}

public sealed record JwtPayload(string Subject, string Role, DateTimeOffset ExpiresUtc);
