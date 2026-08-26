using System.Net;

namespace Centralita.ApiClient;

public sealed record ApiProblem(
    HttpStatusCode Status,
    string? Title,
    string? Detail,
    string? ErrorId,
    IReadOnlyDictionary<string, string[]> Errors);

public sealed class ApiException(ApiProblem problem)
    : Exception(problem.Detail ?? problem.Title ?? $"HTTP {(int)problem.Status}")
{
    public ApiProblem Problem { get; } = problem;
}
