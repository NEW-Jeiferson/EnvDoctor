namespace EnvDoctor.Api.Data.Entities;

/// <summary>Proyecto analizado, identificado por el nombre de su carpeta.</summary>
public class Project
{
    public const int NameMaxLength = 200;

    public Guid Id { get; set; }
    public required string Name { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? LastScanAt { get; set; }

    public List<ScanRecord> Scans { get; set; } = [];
    public ConsentRecord? Consent { get; set; }
}
