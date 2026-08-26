
namespace centralita.Models;

public class ZonaDto
{
    public long Id { get; set; }

    public string? Direccion { get; set; }

    public string? Descripcion { get; set; }

    public UrbanizacionDto? Urbanizacion { get; set; }

    public string NombreZona
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(Direccion))
            {
                return Direccion;
            }

            if (!string.IsNullOrWhiteSpace(Descripcion))
            {
                return Descripcion;
            }

            return $"Zona {Id}";
        }
    }

    public string NombreUrbanizacion
    {
        get
        {
            if (Urbanizacion == null)
            {
                return string.Empty;
            }

            return Urbanizacion.Nombre;
        }
    }

    public override string ToString()
    {
        return NombreZona;
    }
}