using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using EnvDoctor.Api.Ai;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EnvDoctor.Api.Tests;

/// <summary>
/// Prueba el cliente real de Gemini (SDK Google.GenAI) contra un servidor HTTP local que imita a la API:
/// responde lo que cada prueba indica o no responde nunca (tiempo de espera). No sale a Internet
/// y la clave es falsa.
/// </summary>
public sealed class AiClientTests : IDisposable
{
    private readonly FakeGeminiServer _server = new();

    private static readonly AiRequest Request = new("Instrucciones de prueba", "Pregunta de prueba");

    private AiClient CreateClient(int timeoutSeconds = 5) => new(
        Options.Create(new AiOptions
        {
            Provider = "gemini",
            Model = "modelo-de-prueba",
            BaseUrl = _server.BaseUrl,
            ApiKey = "clave-" + "falsa-de-prueba",
            TimeoutSeconds = timeoutSeconds,
        }),
        NullLogger<AiClient>.Instance);

    private static string GeminiResponse(string text, string finishReason = "STOP") => JsonSerializer.Serialize(new
    {
        candidates = new[]
        {
            new
            {
                content = new { role = "model", parts = new[] { new { text } } },
                finishReason,
            },
        },
    });

    [Fact]
    public async Task Envia_instrucciones_y_esquema_y_lee_la_respuesta_json()
    {
        _server.Respond(200, GeminiResponse(
            """{"answer":"Instala el SDK.","citations":[{"findingId":"DOTNET001","file":"global.json"}]}"""));
        using var client = CreateClient();

        var completion = await client.CompleteAsync(Request, CancellationToken.None);

        Assert.Equal("Instala el SDK.", completion.Answer);
        var citation = Assert.Single(completion.Citations);
        Assert.Equal("DOTNET001", citation.FindingId);
        Assert.Equal("global.json", citation.File);

        var sent = Assert.Single(_server.Requests);
        Assert.Contains("modelo-de-prueba:generateContent", sent.Path);
        Assert.Contains("Instrucciones de prueba", sent.Body);
        Assert.Contains("Pregunta de prueba", sent.Body);
        Assert.Contains("application/json", sent.Body);
        Assert.Contains("findingId", sent.Body);
    }

    [Fact]
    public async Task Un_429_del_proveedor_se_convierte_en_AiRateLimitedException()
    {
        _server.Respond(429, """{"error":{"code":429,"message":"Cuota agotada (prueba)","status":"RESOURCE_EXHAUSTED"}}""");
        using var client = CreateClient();

        await Assert.ThrowsAsync<AiRateLimitedException>(() => client.CompleteAsync(Request, CancellationToken.None));
        Assert.Single(_server.Requests); // sin reintentos automáticos
    }

    [Theory]
    [InlineData(500, AiClient.RetryAttempts)]
    [InlineData(503, AiClient.RetryAttempts)]
    [InlineData(400, 1)]
    public async Task Otros_errores_http_se_convierten_en_AiUnavailableException(int status, int expectedRequests)
    {
        _server.Respond(status, Error(status));
        using var client = CreateClient();

        await Assert.ThrowsAsync<AiUnavailableException>(() => client.CompleteAsync(Request, CancellationToken.None));
        Assert.Equal(expectedRequests, _server.Requests.Count); // solo los 5xx se reintentan
    }

    [Fact]
    public async Task Un_503_pasajero_se_reintenta_y_luego_responde()
    {
        _server.Respond(200, GeminiResponse("""{"answer":"Listo.","citations":[]}"""));
        _server.Enqueue(503, Error(503));
        using var client = CreateClient();

        var completion = await client.CompleteAsync(Request, CancellationToken.None);

        Assert.Equal("Listo.", completion.Answer);
        Assert.Equal(2, _server.Requests.Count);
    }

    private static string Error(int status) =>
        "{\"error\":{\"code\":" + status + ",\"message\":\"Error de prueba\",\"status\":\"ERROR\"}}";

    [Theory]
    [InlineData("SAFETY")]
    [InlineData("MAX_TOKENS")]
    [InlineData("RECITATION")]
    public async Task Una_respuesta_bloqueada_o_cortada_se_convierte_en_AiUnavailableException(string finishReason)
    {
        _server.Respond(200, GeminiResponse("""{"answer":"incompleta""", finishReason));
        using var client = CreateClient();

        await Assert.ThrowsAsync<AiUnavailableException>(() => client.CompleteAsync(Request, CancellationToken.None));
    }

    [Fact]
    public async Task Una_consulta_bloqueada_se_convierte_en_AiUnavailableException()
    {
        _server.Respond(200, """{"promptFeedback":{"blockReason":"SAFETY"}}""");
        using var client = CreateClient();

        await Assert.ThrowsAsync<AiUnavailableException>(() => client.CompleteAsync(Request, CancellationToken.None));
    }

    [Fact]
    public async Task Una_respuesta_vacia_se_convierte_en_AiUnavailableException()
    {
        _server.Respond(200, """{"candidates":[]}""");
        using var client = CreateClient();

        await Assert.ThrowsAsync<AiUnavailableException>(() => client.CompleteAsync(Request, CancellationToken.None));
    }

    [Fact]
    public async Task Un_tiempo_de_espera_agotado_se_convierte_en_AiUnavailableException()
    {
        _server.Hang();
        using var client = CreateClient(timeoutSeconds: 1);

        // AiUnavailableException es lo que el controlador traduce a 502.
        var error = await Assert.ThrowsAsync<AiUnavailableException>(
            () => client.CompleteAsync(Request, CancellationToken.None));

        Assert.NotNull(error.InnerException);
    }

    [Fact]
    public async Task Si_el_cliente_cancela_la_peticion_la_cancelacion_se_propaga()
    {
        _server.Hang();
        using var client = CreateClient(timeoutSeconds: 30);
        using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.CompleteAsync(Request, cancel.Token));
    }

    [Fact]
    public async Task Sin_clave_no_llama_al_proveedor()
    {
        using var client = new AiClient(
            Options.Create(new AiOptions { Provider = "gemini", BaseUrl = _server.BaseUrl }),
            NullLogger<AiClient>.Instance);

        if (client.IsConfigured)
        {
            // La máquina tiene AI_API_KEY definida: esta comprobación no aplica.
            return;
        }

        await Assert.ThrowsAsync<AiUnavailableException>(() => client.CompleteAsync(Request, CancellationToken.None));
        Assert.Empty(_server.Requests);
    }

    [Fact]
    public void Otro_proveedor_no_esta_soportado()
    {
        using var client = new AiClient(
            Options.Create(new AiOptions { Provider = "otro", ApiKey = "clave-" + "falsa" }),
            NullLogger<AiClient>.Instance);

        Assert.False(client.IsConfigured);
    }

    public void Dispose() => _server.Dispose();

    /// <summary>Servidor HTTP mínimo sobre TCP, solo para estas pruebas.</summary>
    private sealed class FakeGeminiServer : IDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource _stop = new();
        private readonly List<TcpClient> _connections = [];
        private int _status = 200;
        private string? _body;
        private bool _hang;
        private readonly Queue<(int Status, string Body)> _queue = new();

        public FakeGeminiServer()
        {
            _listener.Start();
            _ = AcceptLoopAsync();
        }

        public string BaseUrl => $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/";

        public List<(string Path, string Body)> Requests { get; } = [];

        public void Respond(int status, string body)
        {
            _status = status;
            _body = body;
            _hang = false;
        }

        public void Hang() => _hang = true;

        /// <summary>Respuesta para la próxima petición; después vuelve a la indicada con <see cref="Respond"/>.</summary>
        public void Enqueue(int status, string body)
        {
            lock (_queue)
            {
                _queue.Enqueue((status, body));
            }
        }

        private async Task AcceptLoopAsync()
        {
            try
            {
                while (!_stop.IsCancellationRequested)
                {
                    var connection = await _listener.AcceptTcpClientAsync(_stop.Token);
                    lock (_connections)
                    {
                        _connections.Add(connection);
                    }

                    _ = HandleAsync(connection);
                }
            }
            catch (Exception ex) when (ex is OperationCanceledException or SocketException or ObjectDisposedException)
            {
            }
        }

        private async Task HandleAsync(TcpClient connection)
        {
            try
            {
                var stream = connection.GetStream();
                var (path, body) = await ReadRequestAsync(stream);
                lock (Requests)
                {
                    Requests.Add((path, body));
                }

                if (_hang)
                {
                    return; // no responde: el cliente agota su tiempo de espera
                }

                var (status, text) = (_status, _body ?? "{}");
                lock (_queue)
                {
                    if (_queue.Count > 0)
                    {
                        (status, text) = _queue.Dequeue();
                    }
                }

                var payload = Encoding.UTF8.GetBytes(text);
                var head = Encoding.ASCII.GetBytes(
                    $"HTTP/1.1 {status} Prueba\r\nContent-Type: application/json\r\nContent-Length: {payload.Length}\r\nConnection: close\r\n\r\n");
                await stream.WriteAsync(head);
                await stream.WriteAsync(payload);
                await stream.FlushAsync();
                connection.Close();
            }
            catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
            {
            }
        }

        private static async Task<(string Path, string Body)> ReadRequestAsync(NetworkStream stream)
        {
            var buffer = new List<byte>();
            var chunk = new byte[4096];
            int headerEnd;
            while ((headerEnd = IndexOf(buffer, "\r\n\r\n"u8.ToArray())) < 0)
            {
                var read = await stream.ReadAsync(chunk);
                if (read == 0)
                {
                    return (string.Empty, string.Empty);
                }

                buffer.AddRange(chunk.AsSpan(0, read).ToArray());
            }

            var headers = Encoding.ASCII.GetString(buffer.GetRange(0, headerEnd).ToArray());
            var path = headers.Split("\r\n")[0].Split(' ')[1];
            var length = headers.Split("\r\n")
                .Where(h => h.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                .Select(h => int.Parse(h["Content-Length:".Length..].Trim()))
                .FirstOrDefault();

            var bodyStart = headerEnd + 4;
            while (buffer.Count - bodyStart < length)
            {
                var read = await stream.ReadAsync(chunk);
                if (read == 0)
                {
                    break;
                }

                buffer.AddRange(chunk.AsSpan(0, read).ToArray());
            }

            var body = Encoding.UTF8.GetString(buffer.GetRange(bodyStart, Math.Min(length, buffer.Count - bodyStart)).ToArray());
            return (path, body);
        }

        private static int IndexOf(List<byte> data, byte[] pattern)
        {
            for (var i = 0; i <= data.Count - pattern.Length; i++)
            {
                var match = true;
                for (var j = 0; j < pattern.Length && match; j++)
                {
                    match = data[i + j] == pattern[j];
                }

                if (match)
                {
                    return i;
                }
            }

            return -1;
        }

        public void Dispose()
        {
            _stop.Cancel();
            _listener.Stop();
            lock (_connections)
            {
                foreach (var connection in _connections)
                {
                    connection.Dispose();
                }
            }

            _stop.Dispose();
        }
    }
}
