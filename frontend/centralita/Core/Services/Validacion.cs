using System.Text.RegularExpressions;

namespace centralita.Core.Services;

/// <summary>Reglas de entrada compartidas y alineadas con los DTO del backend.</summary>
public static class Validacion
{
    private static readonly Regex MatriculaRegex = new Regex("^[A-Za-z0-9-]{4,7}$");
    private static readonly Regex NifRegex = new Regex("^[A-Za-z0-9-]{5,30}$");
    private static readonly Regex TelefonoRegex = new Regex("^[+0-9() .-]{6,30}$");

    public static string? Vehiculo(string matricula, string marca, string modelo, string? detalles)
    {
        if (string.IsNullOrWhiteSpace(matricula) || string.IsNullOrWhiteSpace(marca) || string.IsNullOrWhiteSpace(modelo))
            return "Matrícula, marca y modelo son obligatorios.";
        if (!MatriculaRegex.IsMatch(matricula.Trim()))
            return "La matrícula debe tener entre 4 y 7 caracteres alfanuméricos o guiones.";
        if (marca.Trim().Length > 20)
            return "La marca no puede superar los 20 caracteres.";
        if (modelo.Trim().Length > 20)
            return "El modelo no puede superar los 20 caracteres.";
        if (detalles?.Trim().Length > 200)
            return "Los detalles no pueden superar los 200 caracteres.";
        return null;
    }

    public static string? Residente(string nif, string nombre, string apellidos, string telefono)
    {
        if (string.IsNullOrWhiteSpace(nif) || string.IsNullOrWhiteSpace(nombre) ||
            string.IsNullOrWhiteSpace(apellidos) || string.IsNullOrWhiteSpace(telefono))
            return "NIF, nombre, apellidos y teléfono son obligatorios.";
        if (!NifRegex.IsMatch(nif.Trim()))
            return "El NIF debe tener entre 5 y 30 caracteres alfanuméricos o guiones.";
        if (nombre.Trim().Length > 30)
            return "El nombre no puede superar los 30 caracteres.";
        if (apellidos.Trim().Length > 50)
            return "Los apellidos no pueden superar los 50 caracteres.";
        if (!TelefonoRegex.IsMatch(telefono.Trim()))
            return "El teléfono debe tener entre 6 y 30 caracteres y un formato válido.";
        return null;
    }

    public static bool Telefono(string? telefono, out string error)
    {
        if (string.IsNullOrWhiteSpace(telefono) || !TelefonoRegex.IsMatch(telefono.Trim()))
        {
            error = "Introduzca un teléfono válido de entre 6 y 30 caracteres.";
            return false;
        }
        error = string.Empty;
        return true;
    }

    public static string? Cuenta(string usuario, string? password, bool passwordObligatoria)
    {
        if (string.IsNullOrWhiteSpace(usuario))
            return "Indica el nombre de usuario.";
        if (usuario.Trim().Length > 30)
            return "El usuario no puede superar los 30 caracteres.";
        if (passwordObligatoria && string.IsNullOrWhiteSpace(password))
            return "Indica una contraseña.";
        if (!string.IsNullOrEmpty(password) && (password.Length < 8 || password.Length > 72))
            return "La contraseña debe tener entre 8 y 72 caracteres.";
        return null;
    }
}
