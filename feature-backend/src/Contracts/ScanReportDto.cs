using System.ComponentModel.DataAnnotations;
using EnvDoctor.Api.Data.Entities;
using EnvDoctor.Api.Validation;

namespace EnvDoctor.Api.Contracts;

/// <summary>Informe tal como lo envía el CLI (contrato 0.1).</summary>
public sealed class ScanReportDto : IValidatableObject
{
    [Required]
    [AllowedValues(ReportContract.SchemaVersion, ErrorMessage = "schemaVersion debe ser \"0.1\".")]
    public string? SchemaVersion { get; init; }

    [Required]
    [StringLength(Project.NameMaxLength)]
    [ProjectName]
    public string? ProjectName { get; init; }

    [Required]
    public DateTimeOffset? GeneratedAt { get; init; }

    [Required]
    [MaxLength(ReportContract.MaxFiles)]
    public List<ScannedFileDto>? Files { get; init; }

    [Required]
    [MaxLength(ReportContract.MaxFindings)]
    public List<FindingDto>? Findings { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Files is not null && Files.Any(f => f is null))
        {
            yield return new ValidationResult("files no puede contener elementos nulos.", [nameof(Files)]);
        }

        if (Findings is not null && Findings.Any(f => f is null))
        {
            yield return new ValidationResult("findings no puede contener elementos nulos.", [nameof(Findings)]);
        }
    }
}

public sealed class ScannedFileDto
{
    [Required]
    [StringLength(ScannedFile.PathMaxLength)]
    [RelativePath]
    public string? Path { get; init; }

    [Required]
    [AllowedValues(
        "dotnet-project", "dotnet-solution", "dotnet-sdk", "node",
        "node-lock", "python", "dockerfile", "compose",
        ErrorMessage = "type no es un tipo de archivo permitido por el contrato 0.1.")]
    public string? Type { get; init; }
}

public sealed class FindingDto
{
    [Required]
    [StringLength(FindingRecord.RuleIdMaxLength)]
    public string? Id { get; init; }

    [Required]
    [AllowedValues("info", "warning", "error", ErrorMessage = "severity debe ser info, warning o error.")]
    public string? Severity { get; init; }

    [Required]
    [StringLength(FindingRecord.CategoryMaxLength)]
    public string? Category { get; init; }

    [Required]
    [StringLength(FindingRecord.MessageMaxLength)]
    public string? Message { get; init; }

    [StringLength(FindingRecord.FileMaxLength)]
    [RelativePath]
    public string? File { get; init; }

    [StringLength(FindingRecord.RecommendationMaxLength)]
    public string? Recommendation { get; init; }
}
