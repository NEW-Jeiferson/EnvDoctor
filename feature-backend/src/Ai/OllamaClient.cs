using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace EnvDoctor.Api.Ai;

/// <summary>
/// Cliente de IA local con Ollama (RFC-009): POST {BaseUrl}/api/chat sin streaming, sin "thinking" y con
/// salida estructurada según <see cref="AiAnswer.Schema"/>. Nada sale del equipo y no hace falta clave.
/// Cualquier fallo (Ollama apagado, modelo sin descargar, respuesta cortada o vacía, tiempo agotado) se
/// convierte en <see cref="AiUnavailableException"/> (502). No hay reintentos: si Ollama no está, falla rápido.
/// </summary>
public sealed class OllamaClient : IAiClient
{
    public const string SupportedProvider = "ollama";

    /// <summary>Temperatura baja: respuestas más estables y fieles a los hallazgos.</summary>
    public const double Temperature = 0.2;

    private static readonly JsonNode Format = JsonNode.Parse(AiAnswer.Schema)!;

    private readonly HttpClient _http;
    private readonly AiOptions _options;
    private readonly ILogger<OllamaClient> _logger;

    public OllamaClient(HttpClient http, IOptions<AiOptions> options, ILogger<OllamaClient> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
        _http.Timeout = TimeSpan.FromSeconds(_options.TimeoutSeconds);
    }

    public string Provider => _options.Provider;

    public bool IsConfigured =>
        string.Equals(_options.Provider, SupportedProvider, StringComparison.OrdinalIgnoreCase)
        && Uri.TryCreate(_options.BaseUrl, UriKind.Absolute, out _);

    public async Task<AiCompletion> CompleteAsync(AiRequest request, CancellationToken ct)
    {
        if (!IsConfigured)
        {
            throw new AiUnavailableException("El proveedor de IA no está configurado.");
        }

        var body = new ChatRequest(
            _options.Model,
            Stream: false,
            Think: false,
            [new ChatMessage("system", request.SystemPrompt), new ChatMessage("user", request.UserPrompt)],
            Format,
            new ChatOptions(_options.MaxTokens, Temperature));

        ChatResponse? response;
        try
        {
            using var http = await _http.PostAsJsonAsync(ChatUri(), body, ct);
            if (!http.IsSuccessStatusCode)
            {
                // Solo el código: ni la pregunta, ni los hallazgos, ni el cuerpo de la respuesta van al log.
                // 404 suele ser el modelo sin descargar (ollama pull).
                _logger.LogWarning("Ollama respondió con error (HTTP {Status}).", (int)http.StatusCode);
                throw new AiUnavailableException((int)http.StatusCode == StatusCodes.Status404NotFound
                    ? "El modelo de IA no está disponible en Ollama."
                    : "El proveedor de IA respondió con un error.");
            }

            response = await http.Content.ReadFromJsonAsync<ChatResponse>(ct);
        }
        catch (Exception ex) when (ex is not AiUnavailableException && !ct.IsCancellationRequested)
        {
            // Ollama apagado (conexión rechazada), tiempo agotado (cancelación sin que el cliente cancele)
            // o respuesta que no es JSON: 502. Si el cliente canceló la petición, la excepción se propaga.
            _logger.LogWarning("Fallo al llamar a Ollama: {Error}.", ex.GetType().Name);
            throw new AiUnavailableException("El proveedor de IA no respondió.", ex);
        }

        return AiAnswer.Parse(ExtractText(response));
    }

    private Uri ChatUri() => new(new Uri(_options.BaseUrl!.TrimEnd('/') + "/"), "api/chat");

    /// <summary>Una respuesta cortada (límite de tokens), sin terminar o vacía no se puede usar: 502.</summary>
    private string ExtractText(ChatResponse? response)
    {
        if (response is null)
        {
            throw new AiUnavailableException("El proveedor de IA no devolvió ninguna respuesta.");
        }

        if (string.Equals(response.DoneReason, "length", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("La respuesta de Ollama quedó cortada (done_reason {Reason}).", response.DoneReason);
            throw new AiUnavailableException("La respuesta del proveedor de IA quedó cortada.");
        }

        var text = response.Message?.Content;
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new AiUnavailableException("El proveedor de IA devolvió una respuesta vacía.");
        }

        return text;
    }

    private sealed record ChatRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("stream")] bool Stream,
        [property: JsonPropertyName("think")] bool Think,
        [property: JsonPropertyName("messages")] IReadOnlyList<ChatMessage> Messages,
        [property: JsonPropertyName("format")] JsonNode Format,
        [property: JsonPropertyName("options")] ChatOptions Options);

    private sealed record ChatMessage(
        [property: JsonPropertyName("role")] string Role,
        [property: JsonPropertyName("content")] string Content);

    private sealed record ChatOptions(
        [property: JsonPropertyName("num_predict")] int NumPredict,
        [property: JsonPropertyName("temperature")] double Temperature);

    private sealed record ChatResponse(
        [property: JsonPropertyName("message")] ChatMessage? Message,
        [property: JsonPropertyName("done")] bool Done,
        [property: JsonPropertyName("done_reason")] string? DoneReason);
}
