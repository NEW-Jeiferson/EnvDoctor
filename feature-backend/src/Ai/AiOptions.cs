namespace EnvDoctor.Api.Ai;

/// <summary>
/// Sección "Ai" de la configuración. La clave nunca va aquí: se lee de la variable de entorno
/// AI_API_KEY o de user-secrets ("Ai:ApiKey") en desarrollo.
/// </summary>
public sealed class AiOptions
{
    public const string SectionName = "Ai";
    public const string ApiKeyVariable = "AI_API_KEY";

    /// <summary>Proveedor. Por ahora solo "anthropic".</summary>
    public string Provider { get; set; } = "anthropic";

    public string Model { get; set; } = "claude-opus-5-5";

    /// <summary>URL base opcional del proveedor (proxy o entorno de pruebas). Vacía = la oficial.</summary>
    public string? BaseUrl { get; set; }

    /// <summary>Esfuerzo de razonamiento: low, medium, high, xhigh o max.</summary>
    public string Effort { get; set; } = "medium";

    public int MaxTokens { get; set; } = 4000;

    public int TimeoutSeconds { get; set; } = 120;

    /// <summary>Solo para user-secrets en desarrollo; no se escribe en appsettings.</summary>
    public string? ApiKey { get; set; }

    public string? ResolveApiKey()
    {
        var fromEnvironment = Environment.GetEnvironmentVariable(ApiKeyVariable);
        return string.IsNullOrWhiteSpace(fromEnvironment) ? ApiKey : fromEnvironment;
    }
}
