namespace centralita.Models;

public class AlarmaCreateDto
{
    public long ZonaId { get; set; }

    public string Tipo { get; set; } = string.Empty;

    public bool ActivacionManual { get; set; }

    public double? Latitud { get; set; }

    public double? Longitud { get; set; }
}