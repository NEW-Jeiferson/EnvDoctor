namespace EnvDoctor.Api.Ai;

/// <summary>
/// Sección "Ai" de la configuración (RFC-009): IA local con Ollama, sin clave.
/// En Docker Compose se sobrescribe con Ai__Provider, Ai__BaseUrl y Ai__Model.
/// </summary>
public sealed class AiOptions
{
    public const string SectionName = "Ai";

    /// <summary>Proveedor. Solo "ollama" (modelo local).</summary>
    public string Provider { get; set; } = OllamaClient.SupportedProvider;

    /// <summary>Modelo de Ollama. Debe estar descargado (ollama pull).</summary>
    public string Model { get; set; } = "qwen3:4b";

    /// <summary>URL de Ollama: http://localhost:11434 en desarrollo; http://ollama:11434 dentro del Compose.</summary>
    public string? BaseUrl { get; set; } = "http://localhost:11434";

    /// <summary>Máximo de tokens de la respuesta (num_predict).</summary>
    public int MaxTokens { get; set; } = 4000;

    /// <summary>Tiempo de espera de la respuesta. Alto porque en CPU el modelo tarda.</summary>
    public int TimeoutSeconds { get; set; } = 300;
}
