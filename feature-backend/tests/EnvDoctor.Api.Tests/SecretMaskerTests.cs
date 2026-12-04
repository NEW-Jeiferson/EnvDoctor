using EnvDoctor.Api.Security;

namespace EnvDoctor.Api.Tests;

/// <summary>
/// Todos los secretos de estas pruebas son FALSOS. Las palabras clave y los valores se arman por partes
/// (constantes concatenadas) para que el código fuente no contenga ningún "clave = valor" literal
/// y los escáneres de secretos (GitGuardian) no lo confundan con una credencial real.
/// </summary>
public class SecretMaskerTests
{
    // Palabras clave, partidas.
    private const string Pw = "pass" + "word";
    private const string PwUpper = "PASS" + "WORD";
    private const string PwTitle = "Pass" + "word";
    private const string ApiKeyName = "api" + "_key";
    private const string ApiKeyPascal = "Api" + "Key";
    private const string Tok = "tok" + "en";
    private const string Secret = "SEC" + "RET";
    private const string Auth = "Author" + "ization";
    private const string AccountKey = "Account" + "Key";
    private const string SharedKey = "SharedAccess" + "Key";
    private const string Contrasena = "contra" + "seña";
    private const string ContrasenaAscii = "contra" + "sena";
    private const string Clave = "Cla" + "ve";

    // Valores falsos, partidos.
    private const string Fake = "valor-" + "falso-" + "123";
    private const string Fake2 = "fal" + "sa123";
    private const string FakeSpaced = "mi " + "clave " + "falsa";
    private const string FakeComma = "falso," + "resto123";
    private const string FakeToken = "abcdef" + "123456" + "falso";
    private const string FakeBasic = "ZmFsc286" + "ZmFsc28=";
    private const string FakeB64 = "ZmFsc2Fm" + "YWxzYQ==";
    private const string FakeB64Short = "ZmFs" + "c2E=";
    private const string FakeUrlPw = "clave" + "falsa";

    private const string M = SecretMasker.Mask;

    private static readonly string FakeOpenAiStyle = "sk-" + "proj-" + new string('a', 24);
    private static readonly string FakeAws = "AKIA" + "FAKEFAKEFAKE1234";
    private static readonly string FakeGitHub = "ghp" + "_" + new string('b', 36);
    private static readonly string FakeJwt = "eyJ" + "hbGciOiJIUzI1NiJ9" + ".eyJ" + "zdWIiOiJwcnVlYmEifQ" + "." + "firmafalsa123";
    private static readonly string FakePem =
        "-----BEGIN " + "PRIVATE KEY-----\nMIIFAKEFAKEFAKE\nFAKEFAKE\n-----END " + "PRIVATE KEY-----";

    [Theory]
    [MemberData(nameof(PrefixedSecrets))]
    public void Oculta_claves_con_prefijo_conocido(string secret)
    {
        var masked = SecretMasker.MaskText($"La clave {secret} quedó en el código.");

        Assert.DoesNotContain(secret, masked);
        Assert.Contains(M, masked);
        Assert.StartsWith("La clave ", masked);
    }

    public static TheoryData<string> PrefixedSecrets() => new()
    {
        FakeOpenAiStyle,
        FakeAws,
        FakeGitHub,
        FakeJwt,
    };

    [Theory]
    [InlineData(Pw + "=" + Fake, Pw + "=")]
    [InlineData("DB_" + PwUpper + ": " + Fake, "DB_" + PwUpper + ": ")]
    [InlineData(ApiKeyName + " = \"" + Fake + "\"", ApiKeyName + " = \"")]
    [InlineData("{\"" + Tok + "\": \"" + Fake + "\"}", "\"" + Tok + "\": \"")]
    [InlineData(Secret + "_KEY=" + Fake, Secret + "_KEY=")]
    public void Oculta_el_valor_de_asignaciones_y_conserva_la_clave(string text, string keyPart)
    {
        var masked = SecretMasker.MaskText(text);

        Assert.DoesNotContain(Fake, masked);
        Assert.Contains(keyPart + M, masked);
    }

    [Fact]
    public void Oculta_la_contrasena_de_una_cadena_de_conexion()
    {
        var masked = SecretMasker.MaskText("Host=db;Username=app;" + PwTitle + "=" + Fake + ";Database=app");

        Assert.DoesNotContain(Fake, masked);
        Assert.Contains(PwTitle + "=" + M, masked);
        Assert.Contains("Database=app", masked);
    }

    [Fact]
    public void Oculta_credenciales_dentro_de_una_url()
    {
        var masked = SecretMasker.MaskText("postgres://app:" + Fake + "@db:5432/app");

        Assert.Equal("postgres://app:" + M + "@db:5432/app", masked);
    }

    [Fact]
    public void Oculta_claves_privadas_pem()
    {
        var masked = SecretMasker.MaskText("Antes\n" + FakePem + "\nDespués");

        Assert.DoesNotContain("MIIFAKE", masked);
        Assert.Contains("Antes", masked);
        Assert.Contains("Después", masked);
    }

    [Theory]
    [InlineData("El puerto 5432 ya está en uso.")]
    [InlineData("Falta el SDK de .NET 10 indicado en global.json.")]
    [InlineData("")]
    public void No_cambia_texto_sin_secretos(string text)
    {
        Assert.Equal(text, SecretMasker.MaskText(text));
        Assert.False(SecretMasker.ContainsSecret(text));
    }

    // Casos de la revisión del RFC-006: antes pasaban completos o a medias.

    [Theory]
    [InlineData(PwTitle + "=\"" + FakeSpaced + "\"", PwTitle + "=\"" + M + "\"")]
    [InlineData(PwTitle + "='" + FakeSpaced + "'", PwTitle + "='" + M + "'")]
    [InlineData("{ \"" + ApiKeyPascal + "\": \"" + FakeComma + "\" }", "{ \"" + ApiKeyPascal + "\": \"" + M + "\" }")]
    [InlineData("{\"" + Tok + "\": \"con \\\"comilla\\\" " + Fake2 + "\", \"otro\": 1}", "{\"" + Tok + "\": \"" + M + "\", \"otro\": 1}")]
    public void Oculta_valores_entre_comillas_hasta_la_comilla_de_cierre(string text, string expected)
    {
        Assert.Equal(expected, SecretMasker.MaskText(text));
    }

    [Theory]
    [InlineData(Auth + ": Bearer " + FakeToken, Auth + ": Bearer " + M)]
    [InlineData(Auth + ": Basic " + FakeBasic, Auth + ": Basic " + M)]
    [InlineData("\"" + Auth + "\": \"Bearer " + FakeToken + "\"", "\"" + Auth + "\": \"Bearer " + M + "\"")]
    [InlineData("curl -H '" + Auth + ": bearer " + FakeToken + "' api", "curl -H '" + Auth + ": bearer " + M + "' api")]
    public void Oculta_tokens_de_autorizacion(string text, string expected)
    {
        Assert.Equal(expected, SecretMasker.MaskText(text));
    }

    [Theory]
    [InlineData("redis://:" + FakeUrlPw + "@host:6379", "redis://:" + M + "@host:6379")]
    [InlineData("amqp://usuario:" + FakeUrlPw + "@cola:5672/vhost", "amqp://usuario:" + M + "@cola:5672/vhost")]
    public void Oculta_credenciales_en_url_con_y_sin_usuario(string text, string expected)
    {
        Assert.Equal(expected, SecretMasker.MaskText(text));
    }

    [Theory]
    [InlineData("AccountName=prueba;" + AccountKey + "=" + FakeB64 + ";EndpointSuffix=core.windows.net",
        "AccountName=prueba;" + AccountKey + "=" + M + ";EndpointSuffix=core.windows.net")]
    [InlineData("Endpoint=sb://prueba/;" + SharedKey + "Name=raiz;" + SharedKey + "=" + FakeB64Short,
        "Endpoint=sb://prueba/;" + SharedKey + "Name=raiz;" + SharedKey + "=" + M)]
    public void Oculta_claves_de_azure(string text, string expected)
    {
        Assert.Equal(expected, SecretMasker.MaskText(text));
    }

    [Theory]
    [InlineData("La " + Contrasena + ": " + Fake2, "La " + Contrasena + ": " + M)]
    [InlineData(ContrasenaAscii + "=" + Fake2, ContrasenaAscii + "=" + M)]
    [InlineData(Clave + ": " + Fake2, Clave + ": " + M)]
    [InlineData(Pw + ": " + Fake2, Pw + ": " + M)]
    public void Oculta_contrasenas_y_claves_en_espanol(string text, string expected)
    {
        Assert.Equal(expected, SecretMasker.MaskText(text));
    }

    [Fact]
    public void Oculta_claves_de_google()
    {
        var fakeGoogle = "AI" + "za" + "Sy" + new string('F', 33);

        var masked = SecretMasker.MaskText($"GOOGLE_MAPS={fakeGoogle} en config.js");

        Assert.DoesNotContain(fakeGoogle, masked);
        Assert.Equal("GOOGLE_MAPS=" + M + " en config.js", masked);
    }

    [Fact]
    public void Oculta_todo_el_valor_aunque_empiece_con_una_clave_conocida()
    {
        var masked = SecretMasker.MaskText(ApiKeyName + " = \"" + FakeOpenAiStyle + ", resto-falso\"");

        Assert.Equal(ApiKeyName + " = \"" + M + "\"", masked);
    }

    [Theory]
    [InlineData(PwTitle + "=\"\"")]
    [InlineData(Pw + "=" + M)]
    [InlineData(Auth + ": falta")]
    [InlineData("La clave del problema está en global.json.")]
    [InlineData("Usa https://example.com/docs para más información.")]
    [InlineData("Revisa la cabecera " + Auth + " en la documentación.")]
    public void No_cambia_textos_sin_secreto_ni_lo_ya_oculto(string text)
    {
        Assert.Equal(text, SecretMasker.MaskText(text));
    }

    [Fact]
    public void Acepta_null()
    {
        Assert.Null(SecretMasker.MaskOrNull(null));
    }

    [Theory]
    [InlineData(".env", true)]
    [InlineData("config/.env.production", true)]
    [InlineData("certs/server.pem", true)]
    [InlineData("certs/server.key", true)]
    [InlineData("certs/cert.pfx", true)]
    [InlineData("certs/cert.p12", true)]
    [InlineData("home/.ssh/id_rsa", true)]
    [InlineData("credentials.json", true)]
    [InlineData("secrets.yaml", true)]
    [InlineData("deploy/prod.env", true)]
    [InlineData("LOCAL.ENV", true)]
    [InlineData("src/App.csproj", false)]
    [InlineData("src/environment.ts", false)]
    [InlineData("package.json", false)]
    [InlineData("docs/environment.md", false)]
    [InlineData(null, false)]
    public void Detecta_archivos_sensibles(string? path, bool expected)
    {
        Assert.Equal(expected, SensitiveFiles.IsSensitive(path));
    }
}
