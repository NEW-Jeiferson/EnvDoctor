namespace EnvDoctor.Api.Data.Entities;

/// <summary>Hallazgo de un escaneo (findings[] del contrato).</summary>
public class FindingRecord
{
    public const int RuleIdMaxLength = 64;
    public const int SeverityMaxLength = 16;
    public const int CategoryMaxLength = 100;
    public const int MessageMaxLength = 2000;
    public const int FileMaxLength = ScannedFile.PathMaxLength;
    public const int RecommendationMaxLength = 2000;

    public Guid Id { get; set; }
    public Guid ScanRecordId { get; set; }
    public ScanRecord? ScanRecord { get; set; }

    /// <summary>Código de la regla (findings[].id en el contrato).</summary>
    public required string RuleId { get; set; }
    public required string Severity { get; set; }
    public required string Category { get; set; }
    public required string Message { get; set; }
    public string? File { get; set; }
    public string? Recommendation { get; set; }
}
