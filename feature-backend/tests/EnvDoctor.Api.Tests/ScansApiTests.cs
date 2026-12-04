using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using EnvDoctor.Api.Security;
using EnvDoctor.Api.Tests.Support;

namespace EnvDoctor.Api.Tests;

/// <summary>Validación del contrato 0.1 y enmascarado al guardar.</summary>
public class ScansApiTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public ScansApiTests() => _client = _factory.CreateClient();

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task Informe_valido_devuelve_201_con_location()
    {
        var response = await _client.PostAsJsonAsync("/api/scans", Reports.Valid());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        var detail = await _client.GetFromJsonAsync<JsonObject>(response.Headers.Location);
        Assert.Equal("0.1", detail!["schemaVersion"]!.GetValue<string>());
        Assert.Equal("SCAN001", detail["findings"]![0]!["id"]!.GetValue<string>());
    }

    [Theory]
    [InlineData("schemaVersion", "0.2")]
    [InlineData("projectName", "carpeta/otra")]
    [InlineData("projectName", "..")]
    [InlineData("projectName", "")]
    public async Task Campos_de_cabecera_invalidos_devuelven_400(string field, string value)
    {
        var report = Reports.Valid();
        report[field] = value;

        var response = await _client.PostAsJsonAsync("/api/scans", report);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal(400, problem!["status"]!.GetValue<int>());
        Assert.NotNull(problem["errors"]);
    }

    [Fact]
    public async Task Severidad_no_permitida_devuelve_400()
    {
        var report = Reports.Valid();
        report["findings"] = new JsonArray(Reports.Finding("X1", "critical", "mensaje"));

        var response = await _client.PostAsJsonAsync("/api/scans", report);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonObject>();
        Assert.True(problem!["errors"]!.AsObject().ContainsKey("Findings[0].Severity"));
    }

    [Theory]
    [InlineData("../etc/passwd")]
    [InlineData("/etc/passwd")]
    [InlineData("C:/Windows/win.ini")]
    [InlineData("src\\App.csproj")]
    public async Task Rutas_fuera_del_proyecto_devuelven_400(string path)
    {
        var report = Reports.Valid();
        report["files"] = new JsonArray(new JsonObject { ["path"] = path, ["type"] = "dotnet-project" });

        var response = await _client.PostAsJsonAsync("/api/scans", report);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Tipo_de_archivo_no_permitido_devuelve_400()
    {
        var report = Reports.Valid();
        report["files"] = new JsonArray(new JsonObject { ["path"] = "a.exe", ["type"] = "exe" });

        var response = await _client.PostAsJsonAsync("/api/scans", report);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Escaneo_inexistente_devuelve_404()
    {
        var response = await _client.GetAsync($"/api/scans/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Los_secretos_se_enmascaran_antes_de_guardar()
    {
        var fakeKey = "sk-" + new string('z', 30);
        var report = Reports.Valid();
        report["findings"] = new JsonArray(Reports.Finding(
            "ENV001", "error",
            "La cadena tiene Pass" + "word=" + "valor-" + "falso-123; en appsettings.json",
            "appsettings.json",
            $"Quita la clave {fakeKey} del repositorio."));

        var (scanId, _) = await Reports.PostAsync(_client, report);
        var raw = await _client.GetStringAsync($"/api/scans/{scanId}");

        Assert.DoesNotContain("valor-falso-123", raw);
        Assert.DoesNotContain(fakeKey, raw);
        Assert.Contains(SecretMasker.Mask, raw);
    }
}
