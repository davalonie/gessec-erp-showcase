using System.Collections.Generic;

namespace centralita.Core.Services;

public sealed class PaginaResponse<T>
{
    public List<T> Content { get; set; } = new();
    public int TotalElements { get; set; }
    public int TotalPages { get; set; }
    public int Number { get; set; }
    public int Size { get; set; }
}
