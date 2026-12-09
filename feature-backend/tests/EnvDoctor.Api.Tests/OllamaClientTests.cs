using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using EnvDoctor.Api.Ai;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EnvDoctor.Api.Tests;

/// <summary>
/// Prueba el cliente de Ollama con un HttpMessageHandler falso: no sale a la red ni necesita Ollama.
/// </summary>
public sealed class OllamaClientTests
{
    private static readonly AiRequest Request = new("Instrucciones de prueba", "Pregunta de prueba");

    private static OllamaClient CreateClient(FakeHandler handler, AiOptions? options = null) => new(
        new HttpClient(handler),
        Options.Create(options ?? new AiOptions { BaseUrl = "http://ollama-de-prueba:11434", Model = "modelo-de-prueba" }),
        NullLogger<OllamaClient>.Instance);

    private static string ChatResponse(string content, string doneReason = "stop") => JsonSerializer.Serialize(new
    {
        model = "modelo-de-prueba",
        message = new { role = "assistant", content },
        done = true,
        done_reason = doneReason,
    });

    [Fact]
    public async Task Envia_la_peticion_de_chat_y_lee_la_respuesta_json()
    {
        var handler = FakeHandler.Respond(HttpStatusCode.OK, ChatResponse(
            """{"answer":"Instala el SDK.","citations":[{"findingId":"DOTNET001","file":"global.json"}]}"""));
        var client = CreateClient(handler);

        var completion = await client.CompleteAsync(Request, CancellationToken.None);

        Assert.Equal("Instala el SDK.", completion.Answer);
        var citation = Assert.Single(completion.Citations);
        Assert.Equal(new AiCitation("DOTNET001", "global.json"), citation);

        var sent = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, sent.Method);
        Assert.Equal("http://ollama-de-prueba:11434/api/chat", sent.Uri.ToString());

        var body = JsonNode.Parse(sent.Body)!;
        Assert.Equal("modelo-de-prueba", body["model"]!.GetValue<string>());
        Assert.False(body["stream"]!.GetValue<bool>());
        Assert.False(body["think"]!.GetValue<bool>());
        Assert.Equal("system", body["messages"]![0]!["role"]!.GetValue<string>());
        Assert.Equal("Instrucciones de prueba", body["messages"]![0]!["content"]!.GetValue<string>());
        Assert.Equal("user", body["messages"]![1]!["role"]!.GetValue<string>());
        Assert.Equal("Pregunta de prueba", body["messages"]![1]!["content"]!.GetValue<string>());
        Assert.NotNull(body["format"]!["properties"]!["citations"]);
        Assert.Equal(4000, body["options"]!["num_predict"]!.GetValue<int>());
        Assert.Equal(OllamaClient.Temperature, body["options"]!["temperature"]!.GetValue<double>());
    }

    [Fact]
    public async Task Respeta_una_BaseUrl_con_barra_final()
    {
        var handler = FakeHandler.Respond(HttpStatusCode.OK, ChatResponse("""{"answer":"Listo.","citations":[]}"""));
        var client = CreateClient(handler, new AiOptions { BaseUrl = "http://localhost:11434/" });

        await client.CompleteAsync(Request, CancellationToken.None);

        Assert.Equal("http://localhost:11434/api/chat", Assert.Single(handler.Requests).Uri.ToString());
    }

    [Fact]
    public async Task Json_invalido_devuelve_el_texto_sin_citas()
    {
        var client = CreateClient(FakeHandler.Respond(HttpStatusCode.OK, ChatResponse("respuesta libre del modelo")));

        var completion = await client.CompleteAsync(Request, CancellationToken.None);

        Assert.Equal("respuesta libre del modelo", completion.Answer);
        Assert.Empty(completion.Citations);
    }

    [Fact]
    public async Task Una_respuesta_cortada_por_length_da_AiUnavailableException()
    {
        var client = CreateClient(FakeHandler.Respond(HttpStatusCode.OK, ChatResponse("""{"answer":"incomple""", "length")));

        await Assert.ThrowsAsync<AiUnavailableException>(() => client.CompleteAsync(Request, CancellationToken.None));
    }

    [Fact]
    public async Task Una_respuesta_vacia_da_AiUnavailableException()
    {
        var client = CreateClient(FakeHandler.Respond(HttpStatusCode.OK, ChatResponse("   ")));

        await Assert.ThrowsAsync<AiUnavailableException>(() => client.CompleteAsync(Request, CancellationToken.None));
    }

    [Fact]
    public async Task Un_cuerpo_que_no_es_json_da_AiUnavailableException()
    {
        var client = CreateClient(FakeHandler.Respond(HttpStatusCode.OK, "<html>no es Ollama</html>"));

        await Assert.ThrowsAsync<AiUnavailableException>(() => client.CompleteAsync(Request, CancellationToken.None));
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)] // modelo sin descargar
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadRequest)]
    public async Task Un_error_http_de_Ollama_da_AiUnavailableException_sin_reintentos(HttpStatusCode status)
    {
        var handler = FakeHandler.Respond(status, """{"error":"model 'modelo-de-prueba' not found"}""");
        var client = CreateClient(handler);

        await Assert.ThrowsAsync<AiUnavailableException>(() => client.CompleteAsync(Request, CancellationToken.None));
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task Conexion_rechazada_da_AiUnavailableException()
    {
        var handler = FakeHandler.Throw(new HttpRequestException(
            "Conexión rechazada (prueba)", new SocketException((int)SocketError.ConnectionRefused)));
        var client = CreateClient(handler);

        var error = await Assert.ThrowsAsync<AiUnavailableException>(
            () => client.CompleteAsync(Request, CancellationToken.None));

        Assert.IsType<HttpRequestException>(error.InnerException);
        Assert.Single(handler.Requests); // falla rápido, sin reintentos
    }

    [Fact]
    public async Task Tiempo_agotado_da_AiUnavailableException()
    {
        var client = CreateClient(FakeHandler.Hang(), new AiOptions { BaseUrl = "http://localhost:11434", TimeoutSeconds = 1 });

        var error = await Assert.ThrowsAsync<AiUnavailableException>(
            () => client.CompleteAsync(Request, CancellationToken.None));

        Assert.IsAssignableFrom<OperationCanceledException>(error.InnerException);
    }

    [Fact]
    public async Task Si_el_cliente_cancela_la_cancelacion_se_propaga()
    {
        var client = CreateClient(FakeHandler.Hang(), new AiOptions { BaseUrl = "http://localhost:11434", TimeoutSeconds = 30 });
        using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.CompleteAsync(Request, cancel.Token));
    }

    [Theory]
    [InlineData("ollama", "http://localhost:11434", true)]
    [InlineData("OLLAMA", "http://ollama:11434", true)]
    [InlineData("ollama", "", false)]
    [InlineData("ollama", null, false)]
    [InlineData("ollama", "no-es-una-url", false)]
    [InlineData("gemini", "http://localhost:11434", false)]
    public void IsConfigured_solo_con_proveedor_ollama_y_url_valida(string provider, string? baseUrl, bool expected)
    {
        var client = CreateClient(FakeHandler.Hang(), new AiOptions { Provider = provider, BaseUrl = baseUrl });

        Assert.Equal(expected, client.IsConfigured);
    }

    [Fact]
    public async Task Sin_configurar_no_llama_a_Ollama()
    {
        var handler = FakeHandler.Hang();
        var client = CreateClient(handler, new AiOptions { BaseUrl = "" });

        await Assert.ThrowsAsync<AiUnavailableException>(() => client.CompleteAsync(Request, CancellationToken.None));
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public void Valores_por_defecto_apuntan_a_Ollama_local()
    {
        var options = new AiOptions();

        Assert.Equal("ollama", options.Provider);
        Assert.Equal("qwen3:4b", options.Model);
        Assert.Equal("http://localhost:11434", options.BaseUrl);
        Assert.Equal(300, options.TimeoutSeconds);
    }

    /// <summary>Manejador HTTP falso: responde lo indicado, lanza una excepción o no responde nunca.</summary>
    private sealed class FakeHandler : HttpMessageHandler
    {
        private Func<CancellationToken, Task<HttpResponseMessage>> _reply = _ => throw new InvalidOperationException();

        public List<(HttpMethod Method, Uri Uri, string Body)> Requests { get; } = [];

        public static FakeHandler Respond(HttpStatusCode status, string body) => new()
        {
            _reply = _ => Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            }),
        };

        public static FakeHandler Throw(Exception error) => new() { _reply = _ => Task.FromException<HttpResponseMessage>(error) };

        public static FakeHandler Hang() => new()
        {
            _reply = async ct =>
            {
                await Task.Delay(Timeout.Infinite, ct);
                throw new InvalidOperationException();
            },
        };

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(ct);
            Requests.Add((request.Method, request.RequestUri!, body));
            return await _reply(ct);
        }
    }
}
