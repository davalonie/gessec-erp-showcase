using System.Collections.Concurrent;
using Avalonia.Media;

namespace centralita;

/// <summary>
/// Convierte códigos de color hexadecimales en brochas reutilizables.
/// Avalonia no convierte automáticamente <c>string</c> a <see cref="IBrush"/>
/// en los bindings de runtime, por lo que las propiedades de color de los
/// modelos de vista exponen directamente <see cref="IBrush"/> usando este helper.
/// </summary>
public static class Paleta
{
    private static readonly ConcurrentDictionary<string, IBrush> Cache = new();

    public static IBrush Brocha(string hex)
    {
        return Cache.GetOrAdd(hex, clave => new SolidColorBrush(Color.Parse(clave)));
    }
}
