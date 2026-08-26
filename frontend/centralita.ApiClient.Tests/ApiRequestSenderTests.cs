using System.Net;
using Xunit;
using Centralita.Shared.Vehiculos;
using Centralita.ApiClient;
using Centralita.ApiClient.Realtime;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace Centralita.ApiClient.Tests;

public sealed class ApiRequestSenderTests
{
    [Fact]
    public async Task Dos_scopes_no_cruzan_token_ni_endpoint()
    {
        using RecordingHandler handler = new();
        using HttpClient http = new(handler, disposeHandler: false);
        ApiRequestSender first = new(http, new Endpoint("https://one.test/api/v1/"), new Token("token-one"));
        ApiRequestSender second = new(http, new Endpoint("https://two.test/api/v1/"), new Token("token-two"));

        await Task.WhenAll(
            SendAndDisposeAsync(first, TestContext.Current.CancellationToken),
            SendAndDisposeAsync(second, TestContext.Current.CancellationToken));

        Assert.Contains(handler.Requests, item => item == ("https://one.test/api/v1/vehiculos", "token-one"));
        Assert.Contains(handler.Requests, item => item == ("https://two.test/api/v1/vehiculos", "token-two"));
    }

    [Fact]
    public async Task Problem_details_conserva_errores_de_campo_y_error_id()
    {
        using HttpResponseMessage response = new(HttpStatusCode.UnprocessableEntity)
        {
            Content = new StringContent("""{"title":"Datos inválidos","detail":"Revisa el formulario","errorId":"err-42","errores":{"matricula":["Ya existe"]}}""")
        };
        ApiException exception = await Assert.ThrowsAsync<ApiException>(() =>
            ApiRequestSender.EnsureSuccessAsync(response, TestContext.Current.CancellationToken));
        Assert.Equal("err-42", exception.Problem.ErrorId);
        Assert.Equal(["Ya existe"], exception.Problem.Errors["matricula"]);
    }

    [Theory]
    [InlineData("<html>proxy failure</html>")]
    [InlineData("")]
    public async Task Error_no_json_nunca_se_interpreta_como_html(string body)
    {
        using HttpResponseMessage response=new(HttpStatusCode.BadGateway){Content=new StringContent(body)};
        ApiException error=await Assert.ThrowsAsync<ApiException>(() =>
            ApiRequestSender.EnsureSuccessAsync(response, TestContext.Current.CancellationToken));
        Assert.Equal(HttpStatusCode.BadGateway,error.Problem.Status);Assert.DoesNotContain("<html>",error.Message,StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Cancelar_un_scope_no_cancela_otro_usuario()
    {
        using CancellationTokenSource firstSession = new();
        using BlockingHandler handler = new();
        using HttpClient http = new(handler, disposeHandler: false);
        ApiRequestSender first=new(http,new CancelableEndpoint("https://one.test/api/v1/",firstSession.Token),new Token("one"));
        ApiRequestSender second=new(http,new CancelableEndpoint("https://two.test/api/v1/",CancellationToken.None),new Token("two"));
        using HttpRequestMessage firstRequest = new(HttpMethod.Get, "vehiculos");
        Task<HttpResponseMessage> blocked = first.SendAsync(firstRequest, TestContext.Current.CancellationToken);
        firstSession.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async()=>await blocked);
        using HttpRequestMessage secondRequest = new(HttpMethod.Get, "vehiculos");
        using HttpResponseMessage response = await second.SendAsync(
            secondRequest, TestContext.Current.CancellationToken);
        Assert.True(response.IsSuccessStatusCode);
    }

    [Fact]
    public async Task Mutacion_de_vehiculo_envia_la_clave_de_idempotencia()
    {
        using RecordingHandler handler = new() { ResponseContent = """{"id":1,"matricula":"A","marca":"M","modelo":"X"}""" };
        using HttpClient http = new(handler, disposeHandler: false);
        ApiRequestSender sender = new(http, new Endpoint("https://api.test/api/v1/"), new Token("token"));
        VehiculosApiClient client = new(sender);
        await client.CreateAsync(
            new VehiculoRequest { Matricula = "A", Marca = "M", Modelo = "X" },
            "operation-123",
            TestContext.Current.CancellationToken);
        Assert.Equal("operation-123", handler.IdempotencyKeys.Single());
    }

    [Fact]
    public async Task Baja_de_urbanizacion_acepta_respuesta_sin_contenido()
    {
        using NoContentHandler handler = new();
        using HttpClient http = new(handler, disposeHandler: false);
        ApiRequestSender sender = new(http, new Endpoint("https://api.test/api/v1/"), new Token("token"));
        UrbanizacionesApiClient client = new(sender);

        await client.DeactivateAsync(42, "Fin del servicio", "operation-urbanization-42",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpMethod.Patch, handler.Method);
        Assert.Equal("operation-urbanization-42", handler.IdempotencyKey);
    }

    [Fact]
    public void Parser_stomp_recompone_fragmentos_heartbeat_y_utf8()
    {
        StompFrameParser parser=new();byte[] bytes=Encoding.UTF8.GetBytes("\nMESSAGE\ndestination:/topic/alarmas\n\n{\"tipo\":\"Pánico\"}\0\n");
        List<StompFrame> frames=[];foreach(byte[] chunk in bytes.Chunk(3))frames.AddRange(parser.Append(chunk));
        StompFrame frame=Assert.Single(frames);Assert.Equal("MESSAGE",frame.Command);Assert.Equal("/topic/alarmas",frame.Headers["destination"]);Assert.Contains("Pánico",frame.Body);
    }

    [Fact]
    public void Parser_stomp_rechaza_frames_sin_limite()
    {
        StompFrameParser parser=new(8);Assert.Throws<InvalidDataException>(()=>parser.Append(Encoding.UTF8.GetBytes("MESSAGE\n\n12345")));
    }

    private static async Task SendAndDisposeAsync(
        IApiRequestSender sender,
        CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, "vehiculos");
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
    }

    private sealed record Token(string? AccessToken) : IAccessTokenProvider;
    private sealed record Endpoint(Uri BaseUri) : IBackendEndpointProvider
    {
        public Endpoint(string uri) : this(new Uri(uri)) { }
        public CancellationToken SessionCancellation => CancellationToken.None;
    }
    private sealed record CancelableEndpoint(Uri BaseUri,CancellationToken SessionCancellation):IBackendEndpointProvider{public CancelableEndpoint(string uri,CancellationToken token):this(new Uri(uri),token){}}
    private sealed class BlockingHandler : HttpMessageHandler
    {
        [SuppressMessage("Reliability", "CA2000:Dispose objects before losing scope",
            Justification = "HttpClient transfiere la propiedad de la respuesta al llamador.")]
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            if (request.RequestUri!.Host == "one.test")
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }

    private sealed class NoContentHandler : HttpMessageHandler
    {
        public HttpMethod? Method { get; private set; }
        public string? IdempotencyKey { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Method = request.Method;
            IdempotencyKey = request.Headers.TryGetValues("Idempotency-Key", out IEnumerable<string>? values)
                ? values.Single()
                : null;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
        }
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public List<(string Uri, string? Token)> Requests { get; } = [];
        public List<string?> IdempotencyKeys { get; } = [];
        public string? ResponseContent { get; init; }
        [SuppressMessage("Reliability", "CA2000:Dispose objects before losing scope",
            Justification = "HttpClient transfiere la propiedad de la respuesta al llamador.")]
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            lock (Requests)
            {
                Requests.Add((request.RequestUri!.AbsoluteUri, request.Headers.Authorization?.Parameter));
                IdempotencyKeys.Add(request.Headers.TryGetValues("Idempotency-Key", out IEnumerable<string>? values)
                    ? values.Single() : null);
            }
            HttpResponseMessage response = new(HttpStatusCode.OK);
            if (ResponseContent is not null) response.Content = new StringContent(ResponseContent);
            return Task.FromResult(response);
        }
    }
}
