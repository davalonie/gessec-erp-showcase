namespace centralita.Core.Auth;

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
    /// <summary>Mapea el valor del claim del JWT (ROLE_*) al enum.</summary>
    public static RolUsuario DesdeClaim(string? claim)
    {
        return claim switch
        {
            "ROLE_ADMIN" => RolUsuario.Admin,
            "ROLE_JEFE_SEGURIDAD" => RolUsuario.JefeSeguridad,
            "ROLE_OPERADOR" => RolUsuario.Operador,
            "ROLE_VIGILANTE" => RolUsuario.Vigilante,
            "ROLE_RRHH" => RolUsuario.Rrhh,
            "ROLE_DEMO" => RolUsuario.Demo,
            _ => RolUsuario.Desconocido
        };
    }

    public static string Nombre(this RolUsuario rol)
    {
        return rol switch
        {
            RolUsuario.Admin => "Administrador",
            RolUsuario.JefeSeguridad => "Jefe de seguridad",
            RolUsuario.Operador => "Operador",
            RolUsuario.Vigilante => "Vigilante",
            RolUsuario.Rrhh => "RRHH",
            RolUsuario.Demo => "Demostración (solo lectura)",
            _ => "Desconocido"
        };
    }

    /// <summary>
    /// Los roles permitidos deben coincidir con la regla actual del backend para
    /// /api/v1/**. El vigilante usará una app móvil propia en el futuro.
    /// </summary>
    public static bool PuedeAccederEscritorio(this RolUsuario rol)
    {
        return rol is RolUsuario.Admin or RolUsuario.Operador or RolUsuario.Demo;
    }
}
