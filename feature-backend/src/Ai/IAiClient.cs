namespace EnvDoctor.Api.Ai;

/// <summary>Proveedor de IA. La API solo depende de esta interfaz (las pruebas usan un cliente falso).</summary>
public interface IAiClient
{
    /// <summary>Nombre del proveedor configurado (por ejemplo "ollama"). El consentimiento se da por proveedor.</summary>
    string Provider { get; }

    /// <summary>Falso si el proveedor no está soportado o falta su URL: el asistente responde 503.</summary>
    bool IsConfigured { get; }

    Task<AiCompletion> CompleteAsync(AiRequest request, CancellationToken ct);
}

/// <summary>Instrucciones del sistema y mensaje del usuario, ya enmascarados.</summary>
public sealed record AiRequest(string SystemPrompt, string UserPrompt);

/// <summary>Respuesta del modelo. Las citas aún no están validadas contra el escaneo.</summary>
public sealed record AiCompletion(string Answer, IReadOnlyList<AiCitation> Citations);

public sealed record AiCitation(string FindingId, string? File);

/// <summary>El proveedor no respondió, bloqueó la consulta o respondió algo inutilizable (la API devuelve 502).</summary>
public sealed class AiUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>El proveedor rechazó la petición por límite de uso (la API devuelve 429). Ollama no lo usa; se conserva para no cambiar el contrato.</summary>
public sealed class AiRateLimitedException(string message, Exception? inner = null) : Exception(message, inner);
