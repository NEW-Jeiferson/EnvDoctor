using System.Text.Json;
using Anthropic;
using Anthropic.Models.Beta.Messages;
using Microsoft.Extensions.Options;

namespace EnvDoctor.Api.Ai;

/// <summary>
/// Cliente de IA con el SDK oficial de Anthropic. Usa salida estructurada (JSON con answer y citations)
/// y el respaldo de servidor ante rechazos ("fallbacks: default").
/// </summary>
public sealed class AiClient : IAiClient
{
    private const string FallbackBeta = "server-side-fallback-2026-07-01";

    private readonly AiOptions _options;
    private readonly string? _apiKey;
    private readonly ILogger<AiClient> _logger;
    private readonly Lazy<AnthropicClient> _client;

    public AiClient(IOptions<AiOptions> options, ILogger<AiClient> logger)
    {
        _options = options.Value;
        _apiKey = _options.ResolveApiKey();
        _logger = logger;
        _client = new Lazy<AnthropicClient>(CreateClient);
    }

    public string Provider => _options.Provider;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_apiKey)
        && string.Equals(_options.Provider, "anthropic", StringComparison.OrdinalIgnoreCase);

    public async Task<AiCompletion> CompleteAsync(AiRequest request, CancellationToken ct)
    {
        if (!IsConfigured)
        {
            throw new AiUnavailableException("El proveedor de IA no está configurado.");
        }

        BetaMessage response;
        try
        {
            response = await _client.Value.Beta.Messages.Create(new MessageCreateParams
            {
                Model = _options.Model,
                MaxTokens = _options.MaxTokens,
                Betas = [FallbackBeta],
                Fallbacks = new Default(),
                System = request.SystemPrompt,
                OutputConfig = new BetaOutputConfig
                {
                    Effort = _options.Effort,
                    Format = new BetaJsonOutputFormat { Schema = AnswerSchema },
                },
                Messages = [new BetaUserMessageParam { Content = request.UserPrompt }],
            }, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            // Incluye el tiempo de espera agotado (TaskCanceledException sin que el cliente cancele): 502.
            // Si el cliente canceló la petición, la excepción se propaga.
            // Solo el tipo de error: el texto enviado no se registra.
            _logger.LogWarning("Fallo al llamar al proveedor de IA: {Error}", ex.GetType().Name);
            throw new AiUnavailableException("El proveedor de IA no respondió.", ex);
        }

        if (response.StopReason == "refusal")
        {
            throw new AiUnavailableException("El proveedor de IA rechazó la consulta.");
        }

        var text = string.Concat(response.Content
            .Select(b => b.TryPickText(out var t) ? t.Text : string.Empty));

        return Parse(text);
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

    private AnthropicClient CreateClient()
    {
        if (string.IsNullOrWhiteSpace(_options.BaseUrl))
        {
            return new AnthropicClient
            {
                ApiKey = _apiKey,
                Timeout = TimeSpan.FromSeconds(_options.TimeoutSeconds),
            };
        }

        return new AnthropicClient
        {
            ApiKey = _apiKey,
            Timeout = TimeSpan.FromSeconds(_options.TimeoutSeconds),
            BaseUrl = _options.BaseUrl,
        };
    }

    private static readonly Dictionary<string, JsonElement> AnswerSchema = new()
    {
        ["type"] = JsonSerializer.SerializeToElement("object"),
        ["properties"] = JsonSerializer.SerializeToElement(new
        {
            answer = new { type = "string" },
            citations = new
            {
                type = "array",
                items = new
                {
                    type = "object",
                    properties = new
                    {
                        findingId = new { type = "string" },
                        file = new { type = "string" },
                    },
                    required = new[] { "findingId", "file" },
                    additionalProperties = false,
                },
            },
        }),
        ["required"] = JsonSerializer.SerializeToElement(new[] { "answer", "citations" }),
        ["additionalProperties"] = JsonSerializer.SerializeToElement(false),
    };
}
