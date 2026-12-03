using System.ComponentModel.DataAnnotations;
using EnvDoctor.Api.Contracts;
using EnvDoctor.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace EnvDoctor.Api.Controllers;

[ApiController]
[Route("api/scans")]
[Produces("application/json")]
public class ScansController(ScanService scans) : ControllerBase
{
    /// <summary>Recibe un informe del CLI (contrato 0.1) y lo guarda.</summary>
    [HttpPost]
    [Consumes("application/json")]
    [RequestSizeLimit(ReportContract.MaxBodyBytes)]
    [ProducesResponseType<ScanCreatedDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ScanCreatedDto>> Create([FromBody] ScanReportDto report, CancellationToken ct)
    {
        var created = await scans.CreateAsync(report, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Historial de escaneos, del más reciente al más antiguo.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<ScanSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public Task<PagedResult<ScanSummaryDto>> List(
        [FromQuery, StringLength(200)] string? project,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, ScanService.MaxPageSize)] int pageSize = 20,
        CancellationToken ct = default) =>
        scans.ListAsync(project, page, pageSize, ct);

    /// <summary>Informe guardado con sus archivos y hallazgos.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<ScanDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ScanDetailDto>> GetById(Guid id, CancellationToken ct)
    {
        var scan = await scans.GetAsync(id, ct);
        return scan is null ? NotFound() : scan;
    }
}
