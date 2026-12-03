/// <summary>Une el escaneo con los resultados, ordena por gravedad y respeta los límites de la API.</summary>
public static class ReportBuilder
{
    public const int MaxFiles = 5000;
    public const int MaxFindings = 2000;

    public static ScanReport Build(ScanReport scan, IEnumerable<Finding> findings) => scan with
    {
        Files = scan.Files.Take(MaxFiles).ToList(),
        Findings = scan.Findings.Concat(findings)
            .OrderByDescending(f => f.Severity)
            .ThenBy(f => f.Id, StringComparer.Ordinal)
            .ThenBy(f => f.File, StringComparer.Ordinal)
            .Take(MaxFindings)
            .ToList()
    };
}
