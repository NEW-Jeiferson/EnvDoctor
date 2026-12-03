using EnvDoctor.Api.Security;

namespace EnvDoctor.Api.Tests;

/// <summary>
/// Todos los secretos de estas pruebas son FALSOS y se arman por partes para que ningún
/// escáner de secretos los confunda con credenciales reales.
/// </summary>
public class SecretMaskerTests
{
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
        Assert.Contains(SecretMasker.Mask, masked);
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
    [InlineData("password=valor-falso-123", "password=")]
    [InlineData("DB_PASSWORD: valor-falso-123", "DB_PASSWORD: ")]
    [InlineData("api_key = \"valor-falso-123\"", "api_key = \"")]
    [InlineData("{\"token\": \"valor-falso-123\"}", "\"token\": \"")]
    [InlineData("SECRET_KEY=valor-falso-123", "SECRET_KEY=")]
    public void Oculta_el_valor_de_asignaciones_y_conserva_la_clave(string text, string keyPart)
    {
        var masked = SecretMasker.MaskText(text);

        Assert.DoesNotContain("valor-falso-123", masked);
        Assert.Contains(keyPart + SecretMasker.Mask, masked);
    }

    [Fact]
    public void Oculta_la_contrasena_de_una_cadena_de_conexion()
    {
        var masked = SecretMasker.MaskText("Host=db;Username=app;Password=valor-falso-123;Database=app");

        Assert.DoesNotContain("valor-falso-123", masked);
        Assert.Contains("Password=" + SecretMasker.Mask, masked);
        Assert.Contains("Database=app", masked);
    }

    [Fact]
    public void Oculta_credenciales_dentro_de_una_url()
    {
        var masked = SecretMasker.MaskText("postgres://app:valor-falso-123@db:5432/app");

        Assert.Equal("postgres://app:" + SecretMasker.Mask + "@db:5432/app", masked);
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
    [InlineData("Password=\"mi clave falsa\"", "Password=\"[OCULTO]\"")]
    [InlineData("Password='mi clave falsa'", "Password='[OCULTO]'")]
    [InlineData("{ \"ApiKey\": \"falso,resto123\" }", "{ \"ApiKey\": \"[OCULTO]\" }")]
    [InlineData("{\"token\": \"con \\\"comilla\\\" falsa\", \"otro\": 1}", "{\"token\": \"[OCULTO]\", \"otro\": 1}")]
    public void Oculta_valores_entre_comillas_hasta_la_comilla_de_cierre(string text, string expected)
    {
        Assert.Equal(expected, SecretMasker.MaskText(text));
    }

    [Theory]
    [InlineData("Authorization: Bearer abcdef123456falso", "Authorization: Bearer [OCULTO]")]
    [InlineData("Authorization: Basic ZmFsc286ZmFsc28=", "Authorization: Basic [OCULTO]")]
    [InlineData("\"Authorization\": \"Bearer abcdef123456falso\"", "\"Authorization\": \"Bearer [OCULTO]\"")]
    [InlineData("curl -H 'Authorization: bearer abcdef123456falso' api", "curl -H 'Authorization: bearer [OCULTO]' api")]
    public void Oculta_tokens_de_autorizacion(string text, string expected)
    {
        Assert.Equal(expected, SecretMasker.MaskText(text));
    }

    [Theory]
    [InlineData("redis://:clavefalsa@host:6379", "redis://:[OCULTO]@host:6379")]
    [InlineData("amqp://usuario:clavefalsa@cola:5672/vhost", "amqp://usuario:[OCULTO]@cola:5672/vhost")]
    public void Oculta_credenciales_en_url_con_y_sin_usuario(string text, string expected)
    {
        Assert.Equal(expected, SecretMasker.MaskText(text));
    }

    [Theory]
    [InlineData("AccountName=prueba;AccountKey=ZmFsc2FmYWxzYQ==;EndpointSuffix=core.windows.net",
        "AccountName=prueba;AccountKey=[OCULTO];EndpointSuffix=core.windows.net")]
    [InlineData("Endpoint=sb://prueba/;SharedAccessKeyName=raiz;SharedAccessKey=ZmFsc2E=",
        "Endpoint=sb://prueba/;SharedAccessKeyName=raiz;SharedAccessKey=[OCULTO]")]
    public void Oculta_claves_de_azure(string text, string expected)
    {
        Assert.Equal(expected, SecretMasker.MaskText(text));
    }

    [Theory]
    [InlineData("La contraseña: falsa123", "La contraseña: [OCULTO]")]
    [InlineData("contrasena=falsa123", "contrasena=[OCULTO]")]
    [InlineData("Clave: falsa123", "Clave: [OCULTO]")]
    [InlineData("password: falsa123", "password: [OCULTO]")]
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
        Assert.Equal("GOOGLE_MAPS=[OCULTO] en config.js", masked);
    }

    [Fact]
    public void Oculta_todo_el_valor_aunque_empiece_con_una_clave_conocida()
    {
        var masked = SecretMasker.MaskText("api_key = \"" + FakeOpenAiStyle + ", resto-falso\"");

        Assert.Equal("api_key = \"[OCULTO]\"", masked);
    }

    [Theory]
    [InlineData("Password=\"\"")]
    [InlineData("password=[OCULTO]")]
    [InlineData("Authorization: falta")]
    [InlineData("La clave del problema está en global.json.")]
    [InlineData("Usa https://example.com/docs para más información.")]
    [InlineData("Revisa la cabecera Authorization en la documentación.")]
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
