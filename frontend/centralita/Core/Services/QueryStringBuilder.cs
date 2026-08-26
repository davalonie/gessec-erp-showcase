using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace centralita.Core.Services;

public static class QueryStringBuilder
{
    public static string Build(string path, params (string Name, object? Value)[] parameters)
    {
        IEnumerable<string> encoded = parameters
            .Where(item => item.Value is not null
                && !string.IsNullOrWhiteSpace(Convert.ToString(item.Value, CultureInfo.InvariantCulture)))
            .Select(item => $"{Uri.EscapeDataString(item.Name)}={Uri.EscapeDataString(Convert.ToString(item.Value, CultureInfo.InvariantCulture)!)}");
        string query = string.Join("&", encoded);
        return query.Length == 0 ? path : $"{path}{(path.Contains('?') ? '&' : '?')}{query}";
    }
}
