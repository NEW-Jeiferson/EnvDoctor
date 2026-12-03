using Microsoft.AspNetCore.Mvc;

namespace EnvDoctor.Api.Controllers;

/// <summary>
/// Asistente de IA sobre un informe. Sin endpoints en la Fase 1;
/// se implementa en la Fase 2 (RFC-006) junto con el consentimiento y el enmascarado.
/// </summary>
[ApiController]
[Route("api/assistant")]
public class AssistantController : ControllerBase
{
}
