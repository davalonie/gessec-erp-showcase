using System.Collections.Generic;

namespace centralita.Models;


public class UrbanizacionDto
{
    public long Id { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public override string ToString()
    {
        return Nombre;
    }
}
