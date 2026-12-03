using EnvDoctor.Api.Contracts;
using EnvDoctor.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace EnvDoctor.Api.Controllers;

[ApiController]
[Route("api/projects")]
[Produces("application/json")]
public class ProjectsController(ProjectService projects, ConsentService consents) : ControllerBase
{
    /// <summary>Proyectos con al menos un escaneo recibido.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ProjectDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<ProjectDto>> List(CancellationToken ct) => projects.ListAsync(ct);

    /// <summary>Estado del consentimiento para la IA.</summary>
    [HttpGet("{id:guid}/consent")]
    [ProducesResponseType<ConsentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConsentDto>> GetConsent(Guid id, CancellationToken ct) =>
        await consents.GetAsync(id, ct) is { } dto ? dto : NotFound();

    /// <summary>Otorga el consentimiento para el proveedor de IA configurado.</summary>
    [HttpPut("{id:guid}/consent")]
    [ProducesResponseType<ConsentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConsentDto>> GrantConsent(Guid id, CancellationToken ct) =>
        await consents.GrantAsync(id, ct) is { } dto ? dto : NotFound();

    /// <summary>Revoca el consentimiento.</summary>
    [HttpDelete("{id:guid}/consent")]
    [ProducesResponseType<ConsentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConsentDto>> RevokeConsent(Guid id, CancellationToken ct) =>
        await consents.RevokeAsync(id, ct) is { } dto ? dto : NotFound();
}
