using Avalonia.Media;
using centralita;

namespace centralita.Models;

public class AlarmaDto
{
    public long Id { get; set; }

    public ZonaDto? Zona { get; set; }

    public string Tipo { get; set; } = string.Empty;

    public bool ActivacionManual { get; set; }

    public double? Latitud { get; set; }

    public double? Longitud { get; set; }

    public bool Activa { get; set; } = true;

    public string NombreUrbanizacion
    {
        get
        {
            if (Zona == null)
            {
                return string.Empty;
            }

            return Zona.NombreUrbanizacion;
        }
    }

    public string NombreZona
    {
        get
        {
            if (Zona == null)
            {
                return string.Empty;
            }

            return Zona.NombreZona;
        }
    }

    public string TipoVisual
    {
        get
        {
            return Tipo switch
            {
                "PANICO" => "Pánico",
                "INCENDIO" => "Incendio",
                "HUMO" => "Humo",
                "INTRUSION" => "Intrusión",
                "ASISTENCIA_MEDICA" => "Asistencia médica",
                "AVERIA_TECNICA" => "Avería técnica",
                "CAIDA" => "Caída",
                "INACTIVIDAD" => "Inactividad",
                "SENSOR" => "Sensor",
                "TEST" => "Test",
                _ => Tipo
            };
        }
    }

    public string ActivacionManualVisual
    {
        get
        {
            return ActivacionManual ? "Manual" : "Automática";
        }
    }

    public string CoordenadasVisual
    {
        get
        {
            if (Latitud == null || Longitud == null)
            {
                return "Sin coordenadas";
            }

            return $"{Latitud:0.000000}, {Longitud:0.000000}";
        }
    }

    public string EstadoVisual
    {
        get
        {
            return Activa ? "Activa" : "Inactiva";
        }
    }

    // Colores de la etiqueta de estado. Activa = verde, Inactiva = rojo.
    public IBrush EstadoFg => Paleta.Brocha(Activa ? "#10B981" : "#EF4444");
    public IBrush EstadoBg => Paleta.Brocha(Activa ? "#3310B981" : "#33EF4444");
    public IBrush EstadoBorde => Paleta.Brocha(Activa ? "#9910B981" : "#99EF4444");
}
