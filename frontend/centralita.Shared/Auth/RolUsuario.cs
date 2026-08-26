namespace Centralita.Shared.Auth;

public enum RolUsuario
{
    Desconocido,
    Admin,
    JefeSeguridad,
    Operador,
    Vigilante,
    Rrhh,
    Demo
}

public static class RolUsuarioExtensiones
{
    public static RolUsuario DesdeClaim(string? claim) => claim switch
    {
        "ROLE_ADMIN" => RolUsuario.Admin,
        "ROLE_JEFE_SEGURIDAD" => RolUsuario.JefeSeguridad,
        "ROLE_OPERADOR" => RolUsuario.Operador,
        "ROLE_VIGILANTE" => RolUsuario.Vigilante,
        "ROLE_RRHH" => RolUsuario.Rrhh,
        "ROLE_DEMO" => RolUsuario.Demo,
        _ => RolUsuario.Desconocido
    };

    public static bool PuedeAccederCentralita(this RolUsuario rol) =>
        rol is RolUsuario.Admin or RolUsuario.Operador or RolUsuario.Demo;
}
