namespace centralita.Core.Services;

/// <summary>
/// Tamaño de página global para todos los listados. Se lee de la configuración
/// (<see cref="ConfiguracionData.ElementosPorPagina"/>) y se cachea; cada vista lo
/// consulta al cargar. Llamar a <see cref="Refrescar"/> tras guardar la configuración
/// para que los siguientes listados usen el nuevo valor.
/// </summary>
public static class Paginacion
{
    private const int PorDefecto = 20;
    private const int Minimo = 5;
    private const int Maximo = 100;

    private static int? _tamano;

    /// <summary>Elementos por página configurados (acotado a [5, 100]).</summary>
    public static int TamanoPagina
    {
        get
        {
            _tamano ??= Leer();
            return _tamano.Value;
        }
    }

    /// <summary>Re-lee el valor desde la configuración (tras guardar ajustes).</summary>
    public static void Refrescar() => _tamano = Leer();

    private static int Leer()
    {
        ConfiguracionData d = ConfiguracionApp.Cargar();
        if (int.TryParse(d.ElementosPorPagina, out int n))
            return n < Minimo ? Minimo : (n > Maximo ? Maximo : n);
        return PorDefecto;
    }
}
