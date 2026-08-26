using System;
using System.Text;
using System.Text.Json;

namespace centralita.Core.Auth;

/// <summary>
/// Utilidades para leer claims de un JWT en el cliente. NO valida la firma
/// (eso es responsabilidad del backend); solo decodifica el payload para
/// conocer, por ejemplo, el rol del usuario tras el login.
/// </summary>
public static class JwtUtil
{
    public static string? LeerRol(string token)
    {
        return LeerClaim(token, "rol");
    }

    public static string? LeerUsuario(string token)
    {
        return LeerClaim(token, "sub");
    }

    public static string? LeerClaim(string token, string claim)
    {
        try
        {
            string[] partes = token.Split('.');

            if (partes.Length < 2)
            {
                return null;
            }

            string json = Encoding.UTF8.GetString(DecodificarBase64Url(partes[1]));

            using JsonDocument documento = JsonDocument.Parse(json);

            if (documento.RootElement.TryGetProperty(claim, out JsonElement elemento))
            {
                return elemento.ValueKind == JsonValueKind.String
                    ? elemento.GetString()
                    : elemento.ToString();
            }

            return null;
        }
        catch
        {
            return null;
        }
    }

    private static byte[] DecodificarBase64Url(string entrada)
    {
        string s = entrada.Replace('-', '+').Replace('_', '/');

        switch (s.Length % 4)
        {
            case 2:
                s += "==";
                break;
            case 3:
                s += "=";
                break;
        }

        return Convert.FromBase64String(s);
    }
}
