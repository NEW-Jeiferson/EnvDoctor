namespace EnvDoctor.Api.Data.Entities;

/// <summary>Informe de escaneo recibido desde el CLI (contrato 0.1).</summary>
public class ScanRecord
{
    public const int SchemaVersionMaxLength = 16;

    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public Project? Project { get; set; }

    public required string SchemaVersion { get; set; }
    /// <summary>Momento del análisis según el CLI (UTC).</summary>
    public DateTimeOffset GeneratedAt { get; set; }
    /// <summary>Momento en que la API recibió el informe (UTC).</summary>
    public DateTimeOffset ReceivedAt { get; set; }

    public List<ScannedFile> Files { get; set; } = [];
    public List<FindingRecord> Findings { get; set; } = [];
}
