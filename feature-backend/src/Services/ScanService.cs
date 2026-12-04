using EnvDoctor.Api.Contracts;
using EnvDoctor.Api.Data;
using EnvDoctor.Api.Data.Entities;
using EnvDoctor.Api.Security;
using Microsoft.EntityFrameworkCore;

namespace EnvDoctor.Api.Services;

public class ScanService(AppDbContext db, ProjectService projects, TimeProvider clock)
{
    public const int MaxPageSize = 100;

    /// <summary>Guarda un informe ya validado por el modelo (ScanReportDto).</summary>
    public async Task<ScanCreatedDto> CreateAsync(ScanReportDto report, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var project = await projects.GetOrCreateAsync(report.ProjectName!, now, ct);
        project.LastScanAt = now;

        var scan = new ScanRecord
        {
            Id = Guid.NewGuid(),
            ProjectId = project.Id,
            SchemaVersion = report.SchemaVersion!,
            // PostgreSQL (timestamptz) solo acepta desplazamiento 0.
            GeneratedAt = report.GeneratedAt!.Value.ToUniversalTime(),
            ReceivedAt = now,
            Files = report.Files!
                .Select(f => new ScannedFile { Id = Guid.NewGuid(), Path = f.Path!, Type = f.Type! })
                .ToList(),
            Findings = report.Findings!
                .Select(f => new FindingRecord
                {
                    Id = Guid.NewGuid(),
                    RuleId = f.Id!,
                    Severity = f.Severity!,
                    // Los secretos se enmascaran antes de guardar: el valor original nunca llega a la base.
                    // [OCULTO] puede alargar un texto corto, así que se recorta al máximo de la columna.
                    Category = Fit(SecretMasker.MaskText(f.Category!), FindingRecord.CategoryMaxLength),
                    Message = Fit(SecretMasker.MaskText(f.Message!), FindingRecord.MessageMaxLength),
                    File = f.File,
                    Recommendation = SecretMasker.MaskOrNull(f.Recommendation) is { } r
                        ? Fit(r, FindingRecord.RecommendationMaxLength)
                        : null
                })
                .ToList()
        };

        db.Scans.Add(scan);
        await db.SaveChangesAsync(ct);

        return new ScanCreatedDto(scan.Id, project.Name, scan.ReceivedAt, scan.Findings.Count);
    }

    public async Task<PagedResult<ScanSummaryDto>> ListAsync(string? project, int page, int pageSize, CancellationToken ct)
    {
        var query = db.Scans.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(project))
        {
            query = query.Where(s => s.Project!.Name == project);
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(s => s.ReceivedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new ScanSummaryDto(
                s.Id,
                s.Project!.Name,
                s.SchemaVersion,
                s.GeneratedAt,
                s.ReceivedAt,
                s.Files.Count,
                s.Findings.Count(f => f.Severity == "error"),
                s.Findings.Count(f => f.Severity == "warning"),
                s.Findings.Count(f => f.Severity == "info")))
            .ToListAsync(ct);

        return new PagedResult<ScanSummaryDto>(items, page, pageSize, total);
    }

    public async Task<ScanDetailDto?> GetAsync(Guid id, CancellationToken ct)
    {
        var scan = await db.Scans
            .AsNoTracking()
            .AsSplitQuery()
            .Include(s => s.Project)
            .Include(s => s.Files)
            .Include(s => s.Findings)
            .SingleOrDefaultAsync(s => s.Id == id, ct);

        if (scan is null)
        {
            return null;
        }

        return new ScanDetailDto(
            scan.Id,
            scan.ReceivedAt,
            scan.SchemaVersion,
            scan.Project!.Name,
            scan.GeneratedAt,
            scan.Files
                .OrderBy(f => f.Path, StringComparer.Ordinal)
                .Select(f => new ScannedFileView(f.Path, f.Type))
                .ToList(),
            scan.Findings
                .OrderBy(f => SeverityOrder(f.Severity))
                .ThenBy(f => f.RuleId, StringComparer.Ordinal)
                .Select(f => new FindingView(f.RuleId, f.Severity, f.Category, f.Message, f.File, f.Recommendation))
                .ToList());
    }

    private static string Fit(string text, int maxLength) =>
        text.Length <= maxLength ? text : text[..maxLength];

    private static int SeverityOrder(string severity) => severity switch
    {
        "error" => 0,
        "warning" => 1,
        _ => 2
    };
}
