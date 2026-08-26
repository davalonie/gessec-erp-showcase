namespace centralita.Core.Models;

/// <summary>Separa el código estable enviado a la API del texto visible traducible.</summary>
public sealed record OpcionFiltro(string? Codigo, string Texto)
{
    public override string ToString() => Texto;
}
