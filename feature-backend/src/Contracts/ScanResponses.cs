namespace EnvDoctor.Api.Contracts;

/// <summary>Respuesta de POST /api/scans.</summary>
public sealed record ScanCreatedDto(Guid Id, string ProjectName, DateTimeOffset ReceivedAt, int FindingCount);

/// <summary>Elemento del historial (GET /api/scans).</summary>
public sealed record ScanSummaryDto(
    Guid Id,
    string ProjectName,
    string SchemaVersion,
    DateTimeOffset GeneratedAt,
    DateTimeOffset ReceivedAt,
    int FileCount,
    int ErrorCount,
    int WarningCount,
    int InfoCount);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);

public sealed record ScannedFileView(string Path, string Type);

public sealed record FindingView(
    string Id,
    string Severity,
    string Category,
    string Message,
    string? File,
    string? Recommendation);

/// <summary>
/// Informe guardado (GET /api/scans/{id}): campos del contrato 0.1 más id y receivedAt.
/// </summary>
public sealed record ScanDetailDto(
    Guid Id,
    DateTimeOffset ReceivedAt,
    string SchemaVersion,
    string ProjectName,
    DateTimeOffset GeneratedAt,
    IReadOnlyList<ScannedFileView> Files,
    IReadOnlyList<FindingView> Findings);

/// <summary>Elemento de GET /api/projects.</summary>
public sealed record ProjectDto(Guid Id, string Name, DateTimeOffset CreatedAt, DateTimeOffset? LastScanAt, int ScanCount);
