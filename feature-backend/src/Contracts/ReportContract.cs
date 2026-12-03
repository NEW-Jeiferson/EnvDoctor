namespace EnvDoctor.Api.Contracts;

/// <summary>
/// Límites del contrato del informe (docs/03-contrato-informe.md).
/// Los valores permitidos de severity y files[].type están en los atributos de ScanReportDto.
/// </summary>
public static class ReportContract
{
    public const string SchemaVersion = "0.1";

    public const int MaxFiles = 5000;
    public const int MaxFindings = 2000;

    /// <summary>Tamaño máximo del cuerpo de POST /api/scans (1 MB).</summary>
    public const long MaxBodyBytes = 1024 * 1024;
}
