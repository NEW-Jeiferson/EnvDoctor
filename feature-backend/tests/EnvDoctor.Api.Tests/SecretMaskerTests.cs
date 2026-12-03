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
    [InlineData("src/App.csproj", false)]
    [InlineData("package.json", false)]
    [InlineData("docs/environment.md", false)]
    [InlineData(null, false)]
    public void Detecta_archivos_sensibles(string? path, bool expected)
    {
        Assert.Equal(expected, SensitiveFiles.IsSensitive(path));
    }
}
