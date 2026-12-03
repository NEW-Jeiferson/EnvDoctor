using System.Text.Json;
using System.Text.Json.Nodes;
using Google.GenAI;
using Google.GenAI.Types;
using Microsoft.Extensions.Options;

namespace EnvDoctor.Api.Ai;

/// <summary>
/// Cliente de IA con el SDK oficial de Google (paquete Google.GenAI) para la API de Gemini.
/// Pide salida JSON estructurada (answer y citations) y traduce los errores del proveedor:
/// límite de uso (429) a <see cref="AiRateLimitedException"/>; el resto, a <see cref="AiUnavailableException"/> (502).
/// </summary>
public sealed class AiClient : IAiClient, IDisposable
{
    public const string SupportedProvider = "gemini";

    /// <summary>Intentos en total (el primero y dos reintentos) ante errores 5xx del proveedor.</summary>
    public const int RetryAttempts = 3;

    private readonly AiOptions _options;
    private readonly string? _apiKey;
    private readonly ILogger<AiClient> _logger;
    private readonly Lazy<Client> _client;

    public AiClient(IOptions<AiOptions> options, ILogger<AiClient> logger)
    {
        _options = options.Value;
        _apiKey = _options.ResolveApiKey();
        _logger = logger;
        _client = new Lazy<Client>(CreateClient);
    }

    public string Provider => _options.Provider;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_apiKey)
        && string.Equals(_options.Provider, SupportedProvider, StringComparison.OrdinalIgnoreCase);

    public async Task<AiCompletion> CompleteAsync(AiRequest request, CancellationToken ct)
    {
        if (!IsConfigured)
        {
            throw new AiUnavailableException("El proveedor de IA no está configurado.");
        }

        var config = new GenerateContentConfig
        {
            SystemInstruction = new Content { Parts = [new Part { Text = request.SystemPrompt }] },
            MaxOutputTokens = _options.MaxTokens,
            ResponseMimeType = "application/json",
            ResponseJsonSchema = JsonNode.Parse(AnswerSchema),
        };

        GenerateContentResponse response;
        try
        {
            response = await _client.Value.Models.GenerateContentAsync(_options.Model, request.UserPrompt, config, ct);
        }
        catch (ApiException ex) when (ex.StatusCode == StatusCodes.Status429TooManyRequests)
        {
            // Solo el código: ni la clave, ni la pregunta, ni los hallazgos van al log.
            _logger.LogWarning("El proveedor de IA rechazó la petición por límite de uso (HTTP {Status}).", ex.StatusCode);
            throw new AiRateLimitedException("Se alcanzó el límite de uso del proveedor de IA.", ex);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            // Incluye el tiempo de espera agotado (cancelación sin que el cliente cancele): 502.
            // Si el cliente canceló la petición, la excepción se propaga.
            _logger.LogWarning(
                "Fallo al llamar al proveedor de IA: {Error} (HTTP {Status}).",
                ex.GetType().Name,
                (ex as ApiException)?.StatusCode);
            throw new AiUnavailableException("El proveedor de IA no respondió.", ex);
        }

        return Parse(ExtractText(response));
    }

    /// <summary>
    /// Devuelve el texto de la respuesta. Una consulta bloqueada por los filtros, una respuesta cortada
    /// (límite de tokens) o vacía no se puede usar: se trata como error del proveedor (502).
    /// </summary>
    private string ExtractText(GenerateContentResponse response)
    {
        if (response.PromptFeedback?.BlockReason is { } blocked)
        {
            _logger.LogWarning("El proveedor de IA bloqueó la consulta ({Reason}).", blocked.Value);
            throw new AiUnavailableException("El proveedor de IA bloqueó la consulta.");
        }

        var candidate = response.Candidates?.FirstOrDefault()
            ?? throw new AiUnavailableException("El proveedor de IA no devolvió ninguna respuesta.");

        var finish = candidate.FinishReason?.Value;
        if (finish is not null
            && finish != FinishReason.Stop.Value
            && finish != FinishReason.FinishReasonUnspecified.Value)
        {
            _logger.LogWarning("La respuesta del proveedor de IA terminó con {Reason}.", finish);
            throw new AiUnavailableException(finish == FinishReason.MaxTokens.Value
                ? "La respuesta del proveedor de IA quedó cortada."
                : "El proveedor de IA bloqueó o no completó la respuesta.");
        }

        var text = response.Text;
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new AiUnavailableException("El proveedor de IA devolvió una respuesta vacía.");
        }

        return text;
    }

    /// <summary>Interpreta el JSON del modelo. Si no es JSON válido, devuelve el texto sin citas.</summary>
    public static AiCompletion Parse(string text)
    {
        try
        {
            using var doc = JsonDocument.Parse(text);
            var root = doc.RootElement;
            var answer = root.TryGetProperty("answer", out var a) && a.ValueKind == JsonValueKind.String
                ? a.GetString() ?? string.Empty
                : string.Empty;

            var citations = new List<AiCitation>();
            if (root.TryGetProperty("citations", out var list) && list.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in list.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object
                        || !item.TryGetProperty("findingId", out var id)
                        || id.ValueKind != JsonValueKind.String)
                    {
                        continue;
                    }

                    string? file = item.TryGetProperty("file", out var f) && f.ValueKind == JsonValueKind.String
                        ? f.GetString()
                        : null;
                    citations.Add(new AiCitation(id.GetString()!, string.IsNullOrWhiteSpace(file) ? null : file));
                }
            }

            return new AiCompletion(answer, citations);
        }
        catch (JsonException)
        {
            return new AiCompletion(text, []);
        }
    }

    private Client CreateClient()
    {
        var http = new HttpOptions
        {
            Timeout = checked(_options.TimeoutSeconds * 1000),
            // Reintenta solo los errores transitorios del servidor (por ejemplo 503 "high demand", frecuente en el
            // nivel gratuito). Un 429 (límite de uso) no se reintenta: se informa de inmediato.
            RetryOptions = new HttpRetryOptions
            {
                Attempts = RetryAttempts,
                InitialDelay = 1.0,
                MaxDelay = 4.0,
                HttpStatusCodes = [500, 502, 503, 504],
            },
        };

        if (!string.IsNullOrWhiteSpace(_options.BaseUrl))
        {
            http.BaseUrl = _options.BaseUrl;
        }

        // La clave se pasa de forma explícita (leída de AI_API_KEY o de user-secrets), nunca desde appsettings.
        return new Client(apiKey: _apiKey, httpOptions: http);
    }

    public void Dispose()
    {
        if (_client.IsValueCreated && _client.Value is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }

    // Esquema de la respuesta: { answer: string, citations: [{ findingId: string, file: string }] }.
    private const string AnswerSchema = """
        {
          "type": "object",
          "properties": {
            "answer": { "type": "string" },
            "citations": {
              "type": "array",
              "items": {
                "type": "object",
                "properties": {
                  "findingId": { "type": "string" },
                  "file": { "type": "string" }
                },
                "required": ["findingId", "file"],
                "additionalProperties": false
              }
            }
          },
          "required": ["answer", "citations"],
          "additionalProperties": false
        }
        """;
}
