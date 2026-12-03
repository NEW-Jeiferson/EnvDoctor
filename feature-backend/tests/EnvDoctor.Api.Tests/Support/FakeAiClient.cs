using EnvDoctor.Api.Ai;

namespace EnvDoctor.Api.Tests.Support;

/// <summary>Cliente de IA falso: no sale a la red, guarda lo que se le envió y responde lo indicado.</summary>
public sealed class FakeAiClient : IAiClient
{
    public string Provider { get; set; } = "anthropic";

    public bool IsConfigured { get; set; } = true;

    public AiCompletion Response { get; set; } = new("Respuesta de prueba.", []);

    public bool Fail { get; set; }

    public List<AiRequest> Requests { get; } = [];

    public Task<AiCompletion> CompleteAsync(AiRequest request, CancellationToken ct)
    {
        Requests.Add(request);
        return Fail
            ? throw new AiUnavailableException("Fallo simulado.")
            : Task.FromResult(Response);
    }
}
