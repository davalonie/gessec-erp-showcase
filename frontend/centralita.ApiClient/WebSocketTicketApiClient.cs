using System.Net.Http.Json;

namespace Centralita.ApiClient;

public sealed class WebSocketTicketApiClient(IApiRequestSender sender)
{
    public async Task<string> CreateAsync(CancellationToken ct = default)
    {
        using HttpRequestMessage request = new(HttpMethod.Post, "websocket/ticket");
        using HttpResponseMessage response = await sender.SendAsync(request, ct);
        await ApiRequestSender.EnsureSuccessAsync(response, ct);
        TicketResponse? value = await response.Content.ReadFromJsonAsync<TicketResponse>(JsonDefaults.Options, ct);
        return !string.IsNullOrWhiteSpace(value?.Ticket) ? value.Ticket : throw new InvalidDataException("El servidor no devolvió un ticket WebSocket válido.");
    }
    private sealed record TicketResponse(string Ticket);
}
