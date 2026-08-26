namespace centralita.Web.Auth;

public static class AuthConstants
{
    public const string SessionIdClaim = "centralita_session";
    public const string MustChangePasswordClaim = "must_change_password";

    public const string AdminRole = "ROLE_ADMIN";
    public const string OperatorRole = "ROLE_OPERADOR";
    public const string SecurityChiefRole = "ROLE_JEFE_SEGURIDAD";
    public const string DemoRole = "ROLE_DEMO";

    public static bool CanAccessCentralita(string role) => role is
        AdminRole or OperatorRole or SecurityChiefRole or DemoRole;
}
