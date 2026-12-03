using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace EnvDoctor.Api.Tests.Support;

/// <summary>Informes de ejemplo del contrato 0.1 y ayudas para llamar a la API.</summary>
public static class Reports
{
    public static JsonObject Valid(string projectName = "mi-proyecto") => new()
    {
        ["schemaVersion"] = "0.1",
        ["projectName"] = projectName,
        ["generatedAt"] = "2026-11-27T22:00:00+00:00",
        ["files"] = new JsonArray(
            new JsonObject { ["path"] = "src/App.csproj", ["type"] = "dotnet-project" }),
        ["findings"] = new JsonArray(
            Finding("SCAN001", "warning", "No se encontraron archivos de configuración compatibles.")),
    };

    public static JsonObject Finding(string id, string severity, string message, string? file = null, string? recommendation = null) => new()
    {
        ["id"] = id,
        ["severity"] = severity,
        ["category"] = "escaneo",
        ["message"] = message,
        ["file"] = file,
        ["recommendation"] = recommendation,
    };

    /// <summary>Envía el informe y devuelve (id del escaneo, id del proyecto).</summary>
    public static async Task<(Guid ScanId, Guid ProjectId)> PostAsync(HttpClient client, JsonObject report)
    {
        var created = await client.PostAsJsonAsync("/api/scans", report);
        created.EnsureSuccessStatusCode();
        var body = await created.Content.ReadFromJsonAsync<JsonObject>();
        var scanId = Guid.Parse(body!["id"]!.GetValue<string>());

        var projects = await client.GetFromJsonAsync<JsonArray>("/api/projects");
        var projectId = projects!
            .Select(p => p!.AsObject())
            .Single(p => p["name"]!.GetValue<string>() == report["projectName"]!.GetValue<string>())["id"]!
            .GetValue<string>();

        return (scanId, Guid.Parse(projectId));
    }
}
