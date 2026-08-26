using System.Collections.Generic;

namespace centralita.Core.Services;

/// <summary>Único punto de traducción de códigos de dominio a texto de presentación.</summary>
public static class TextosDominio
{
    private static readonly IReadOnlyDictionary<string, string> Textos = new Dictionary<string, string>
    {
        ["PENDIENTE"] = "Pendiente",
        ["EN_ATENCION"] = "En atención",
        ["RESUELTA"] = "Resuelta",
        ["CANCELADA"] = "Cancelada",
        ["RECIBIDA"] = "Recibida",
        ["VERIFICANDO"] = "Verificando",
        ["CONFIRMADA"] = "Confirmada",
        ["EN_CURSO"] = "En curso",
        ["FALSA"] = "Falsa",
        ["SOLICITUD_ASISTENCIA"] = "Solicitud de asistencia",
        ["ALARMA_ACTIVA"] = "Alarma activa",
        ["INUNDACION"] = "Inundación"
    };

    public static string Mostrar(string? codigo, string vacio = "-")
    {
        if (string.IsNullOrWhiteSpace(codigo)) return vacio;
        string estable = codigo.Trim().ToUpperInvariant().Replace(' ', '_');
        return Textos.TryGetValue(estable, out string? texto) ? texto : codigo;
    }
}
