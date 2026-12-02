namespace EnvDoctor.Api.Data.Entities;

/// <summary>Archivo de configuración detectado en un escaneo (files[] del contrato).</summary>
public class ScannedFile
{
    public const int PathMaxLength = 500;
    public const int TypeMaxLength = 32;

    public Guid Id { get; set; }
    public Guid ScanRecordId { get; set; }
    public ScanRecord? ScanRecord { get; set; }

    public required string Path { get; set; }
    public required string Type { get; set; }
}
