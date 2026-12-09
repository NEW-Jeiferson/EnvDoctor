using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using EnvDoctor.Api.Ai;
using EnvDoctor.Api.Services;
using EnvDoctor.Api.Tests.Support;

namespace EnvDoctor.Api.Tests;

/// <summary>Consentimiento y asistente con un cliente de IA falso.</summary>
public class AssistantApiTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public AssistantApiTests() => _client = _factory.CreateClient();

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private static JsonObject Question(string text = "¿Por qué no compila?") => new() { ["question"] = text };

    private async Task<(Guid ScanId, Guid ProjectId)> CreateScanAsync()
    {
        var report = Reports.Valid();
        report["findings"] = new JsonArray(
            Reports.Finding("DOTNET001", "error", "El SDK pedido en global.json no está instalado.", "global.json"),
            Reports.Finding("NODE002", "warning", "package-lock.json no coincide con package.json.", "package.json"),
            Reports.Finding("ENV001", "warning", "API_" + "KEY=" + "valor-" + "falso-123 está en el archivo.", ".env"));
        return await Reports.PostAsync(_client, report);
    }

    [Fact]
    public async Task Sin_consentimiento_devuelve_403_y_no_llama_a_la_IA()
    {
        var (scanId, _) = await CreateScanAsync();

        var response = await _client.PostAsJsonAsync($"/api/scans/{scanId}/assistant", Question());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(_factory.Ai.Requests);
    }

    [Fact]
    public async Task Consentimiento_se_otorga_consulta_y_revoca()
    {
        var (_, projectId) = await CreateScanAsync();

        var initial = await _client.GetFromJsonAsync<JsonObject>($"/api/projects/{projectId}/consent");
        Assert.False(initial!["granted"]!.GetValue<bool>());

        var granted = await (await _client.PutAsync($"/api/projects/{projectId}/consent", null))
            .Content.ReadFromJsonAsync<JsonObject>();
        Assert.True(granted!["granted"]!.GetValue<bool>());
        Assert.Equal("ollama", granted["provider"]!.GetValue<string>());

        var revoked = await (await _client.DeleteAsync($"/api/projects/{projectId}/consent"))
            .Content.ReadFromJsonAsync<JsonObject>();
        Assert.False(revoked!["granted"]!.GetValue<bool>());
        Assert.NotNull(revoked["revokedAt"]);
    }

    [Fact]
    public async Task Consentimiento_de_proyecto_inexistente_devuelve_404()
    {
        var response = await _client.PutAsync($"/api/projects/{Guid.NewGuid()}/consent", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Revocar_vuelve_a_bloquear_el_asistente()
    {
        var (scanId, projectId) = await CreateScanAsync();
        await _client.PutAsync($"/api/projects/{projectId}/consent", null);
        await _client.DeleteAsync($"/api/projects/{projectId}/consent");

        var response = await _client.PostAsJsonAsync($"/api/scans/{scanId}/assistant", Question());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Consentimiento_de_otro_proveedor_no_vale()
    {
        var (scanId, projectId) = await CreateScanAsync();
        await _client.PutAsync($"/api/projects/{projectId}/consent", null);
        _factory.Ai.Provider = "otro-proveedor";

        var response = await _client.PostAsJsonAsync($"/api/scans/{scanId}/assistant", Question());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Consentimiento_dado_para_gemini_no_vale_con_ollama()
    {
        // RFC-009: los consentimientos de la Fase 2 (gemini) se conservan en la tabla pero dejan de valer.
        var (scanId, projectId) = await CreateScanAsync();
        _factory.Ai.Provider = "gemini";
        await _client.PutAsync($"/api/projects/{projectId}/consent", null);
        _factory.Ai.Provider = "ollama";

        var response = await _client.PostAsJsonAsync($"/api/scans/{scanId}/assistant", Question());
        var consent = await _client.GetFromJsonAsync<JsonObject>($"/api/projects/{projectId}/consent");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(_factory.Ai.Requests);
        Assert.Equal("gemini", consent!["provider"]!.GetValue<string>());
        Assert.Equal("ollama", consent["currentProvider"]!.GetValue<string>());
    }

    [Fact]
    public async Task Ia_sin_configurar_devuelve_503()
    {
        var (scanId, projectId) = await CreateScanAsync();
        await _client.PutAsync($"/api/projects/{projectId}/consent", null);
        _factory.Ai.IsConfigured = false;

        var response = await _client.PostAsJsonAsync($"/api/scans/{scanId}/assistant", Question());

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Empty(_factory.Ai.Requests);
    }

    [Fact]
    public async Task Fallo_del_proveedor_devuelve_502()
    {
        var (scanId, projectId) = await CreateScanAsync();
        await _client.PutAsync($"/api/projects/{projectId}/consent", null);
        _factory.Ai.Fail = true;

        var response = await _client.PostAsJsonAsync($"/api/scans/{scanId}/assistant", Question());

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
    }

    [Fact]
    public async Task Limite_de_uso_del_proveedor_devuelve_429()
    {
        var (scanId, projectId) = await CreateScanAsync();
        await _client.PutAsync($"/api/projects/{projectId}/consent", null);
        _factory.Ai.RateLimited = true;

        var response = await _client.PostAsJsonAsync($"/api/scans/{scanId}/assistant", Question());

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal(429, problem!["status"]!.GetValue<int>());
        Assert.Contains("límite de uso", problem["detail"]!.GetValue<string>());
    }

    [Fact]
    public async Task Descarta_citas_inventadas_y_conserva_las_reales()
    {
        var (scanId, projectId) = await CreateScanAsync();
        await _client.PutAsync($"/api/projects/{projectId}/consent", null);
        _factory.Ai.Response = new AiCompletion(
            "Falta el SDK de .NET indicado en global.json.",
            [
                new AiCitation("DOTNET001", "global.json"),
                new AiCitation("DOTNET001", "global.json"),
                new AiCitation("NODE002", null),
                new AiCitation("INVENTADA999", "global.json"),
                new AiCitation("DOTNET001", "otro-archivo.json"),
            ]);

        var response = await _client.PostAsJsonAsync($"/api/scans/{scanId}/assistant", Question());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonObject>();
        var citations = body!["citations"]!.AsArray()
            .Select(c => (c!["findingId"]!.GetValue<string>(), c["file"]?.GetValue<string>()))
            .ToList();
        Assert.Equal([("DOTNET001", "global.json"), ("NODE002", "package.json")], citations);
        Assert.Equal(3, body["discardedCitations"]!.GetValue<int>());
    }

    [Fact]
    public async Task El_prompt_no_lleva_secretos_ni_el_detalle_de_archivos_sensibles()
    {
        var (scanId, projectId) = await CreateScanAsync();
        await _client.PutAsync($"/api/projects/{projectId}/consent", null);
        var fakeKey = "ghp" + "_" + new string('q', 36);

        await _client.PostAsJsonAsync($"/api/scans/{scanId}/assistant", Question($"¿Sirve el token {fakeKey}?"));

        var request = Assert.Single(_factory.Ai.Requests);
        Assert.DoesNotContain(fakeKey, request.UserPrompt);
        Assert.DoesNotContain("valor-falso-123", request.UserPrompt);
        Assert.DoesNotContain("API_KEY", request.UserPrompt);
        Assert.Contains(AssistantService.SensitiveDetail, request.UserPrompt);
        Assert.Contains("DOTNET001", request.UserPrompt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("a")]
    public async Task Pregunta_vacia_o_corta_devuelve_400(string question)
    {
        var (scanId, _) = await CreateScanAsync();

        var response = await _client.PostAsJsonAsync($"/api/scans/{scanId}/assistant", Question(question));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Pregunta_demasiado_larga_devuelve_400()
    {
        var (scanId, _) = await CreateScanAsync();

        var response = await _client.PostAsJsonAsync($"/api/scans/{scanId}/assistant", Question(new string('x', 1001)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Escaneo_inexistente_devuelve_404()
    {
        var response = await _client.PostAsJsonAsync($"/api/scans/{Guid.NewGuid()}/assistant", Question());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public void Interpreta_la_respuesta_json_del_modelo()
    {
        var completion = AiAnswer.Parse("""{"answer":"Hola","citations":[{"findingId":"A1","file":""},{"findingId":"B2","file":"x.json"},{"sin":"id"}]}""");

        Assert.Equal("Hola", completion.Answer);
        Assert.Equal([new AiCitation("A1", null), new AiCitation("B2", "x.json")], completion.Citations);
    }

    [Theory]
    [InlineData("[1,2,3]")]
    [InlineData("\"solo un texto\"")]
    public void Json_que_no_es_objeto_se_devuelve_sin_citas(string text)
    {
        var completion = AiAnswer.Parse(text);

        Assert.Equal(text, completion.Answer);
        Assert.Empty(completion.Citations);
    }

    [Fact]
    public void Texto_no_json_se_devuelve_sin_citas()
    {
        var completion = AiAnswer.Parse("respuesta libre");

        Assert.Equal("respuesta libre", completion.Answer);
        Assert.Empty(completion.Citations);
    }
}
