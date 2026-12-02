using EnvDoctor.Api.Contracts;
using EnvDoctor.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace EnvDoctor.Api.Controllers;

[ApiController]
[Route("api/projects")]
[Produces("application/json")]
public class ProjectsController(ProjectService projects) : ControllerBase
{
    /// <summary>Proyectos con al menos un escaneo recibido.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ProjectDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<ProjectDto>> List(CancellationToken ct) => projects.ListAsync(ct);
}
