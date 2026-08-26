namespace centralita.Core.Services;

/// <summary>
/// Preferencias de usuario (último usuario que inició sesión; nunca la contraseña).
/// Se persisten dentro del mismo <c>configuracion.json</c> (antes en centralita.json),
/// delegando en <see cref="ConfiguracionApp"/>.
/// </summary>
public static class PreferenciasUsuario
{
    public static string CargarUltimoUsuario()
    {
        return ConfiguracionApp.Cargar().UltimoUsuario;
    }

    public static void GuardarUltimoUsuario(string usuario)
    {
        ConfiguracionData datos = ConfiguracionApp.Cargar();
        datos.UltimoUsuario = usuario ?? string.Empty;
        ConfiguracionApp.Guardar(datos);
    }
}
