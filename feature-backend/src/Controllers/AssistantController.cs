using EnvDoctor.Api.Contracts;
using EnvDoctor.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace EnvDoctor.Api.Controllers;

/// <summary>Asistente de IA sobre un escaneo (RFC-006).</summary>
[ApiController]
[Route("api/scans/{id:guid}/assistant")]
[Produces("application/json")]
public class AssistantController(AssistantService assistant) : ControllerBase
{
    /// <summary>Responde una pregunta citando solo hallazgos de ese escaneo.</summary>
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType<AssistantAnswerDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<AssistantAnswerDto>> Ask(Guid id, [FromBody] AssistantQuestionDto body, CancellationToken ct)
    {
        var result = await assistant.AskAsync(id, body.Question!, ct);
        return result.Status switch
        {
            AssistantStatus.Ok => result.Answer!,
            AssistantStatus.ScanNotFound => NotFound(),
            AssistantStatus.NoConsent => Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Falta el consentimiento",
                detail: "El proyecto no ha dado consentimiento para enviar sus hallazgos al proveedor de IA configurado. Usa PUT /api/projects/{id}/consent."),
            AssistantStatus.AiNotConfigured => Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Asistente no disponible",
                detail: "El proveedor de IA no está configurado (revisa Ai:Provider = ollama y Ai:BaseUrl)."),
            AssistantStatus.AiRateLimited => Problem(
                statusCode: StatusCodes.Status429TooManyRequests,
                title: "Límite de uso de la IA alcanzado",
                detail: "El proveedor de IA rechazó la consulta por límite de uso. Espera un momento e inténtalo de nuevo."),
            _ => Problem(
                statusCode: StatusCodes.Status502BadGateway,
                title: "Error del proveedor de IA",
                detail: "La IA local (Ollama) no respondió: puede estar apagada, sin el modelo descargado o tardar demasiado. Inténtalo de nuevo más tarde.")
        };
    }
}
