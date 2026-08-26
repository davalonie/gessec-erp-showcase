using System.Net.Http.Headers;
using System.Text.Json;

namespace Centralita.ApiClient;

public sealed class ApiRequestSender(
    HttpClient httpClient,
    IBackendEndpointProvider endpointProvider,
    IAccessTokenProvider tokenProvider,
    IApiUnauthorizedHandler? unauthorizedHandler = null) : IApiRequestSender
{
    public async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken = default)
    {
        if (request.RequestUri is null)
            throw new ArgumentException("La petición no contiene una URI.", nameof(request));

        if (!request.RequestUri.IsAbsoluteUri)
            request.RequestUri = new Uri(endpointProvider.BaseUri, request.RequestUri);

        string? token = tokenProvider.AccessToken;
        if (!string.IsNullOrWhiteSpace(token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken, endpointProvider.SessionCancellation);
        HttpResponseMessage response=await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, linked.Token);
        if(response.StatusCode==System.Net.HttpStatusCode.Unauthorized&&!string.IsNullOrWhiteSpace(token))unauthorizedHandler?.OnUnauthorized();
        return response;
    }

    public static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken = default)
    {
        if (response.IsSuccessStatusCode) return;

        ApiProblem problem = await ReadProblemAsync(response, cancellationToken);
        throw new ApiException(problem);
    }

    private static async Task<ApiProblem> ReadProblemAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        string? title = null, detail = null, errorId = null;
        Dictionary<string, string[]> errors = new(StringComparer.OrdinalIgnoreCase);
        try
        {
            string body = await response.Content.ReadAsStringAsync(cancellationToken);
            using JsonDocument json = JsonDocument.Parse(body);
            JsonElement root = json.RootElement;
            title = ReadString(root, "title");
            detail = ReadString(root, "detail") ?? ReadString(root, "message");
            errorId = ReadString(root, "errorId");
            if (root.TryGetProperty("errores", out JsonElement fields) && fields.ValueKind == JsonValueKind.Object)
            {
                foreach (JsonProperty field in fields.EnumerateObject())
                    errors[field.Name] = ReadValues(field.Value);
            }
        }
        catch (JsonException) { }

        return new ApiProblem(response.StatusCode, title, detail, errorId, errors);
    }

    private static string? ReadString(JsonElement root, string name) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty(name, out JsonElement value) &&
        value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static string[] ReadValues(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Array => value.EnumerateArray()
            .Where(item => item.ValueKind == JsonValueKind.String)
            .Select(item => item.GetString()!)
            .ToArray(),
        JsonValueKind.String => [value.GetString()!],
        _ => []
    };
}
