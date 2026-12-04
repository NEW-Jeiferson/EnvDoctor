namespace EnvDoctor.Api.Security;

/// <summary>
/// Archivos excluidos por defecto: de ellos solo se informa que existen;
/// su contenido y el detalle de sus hallazgos nunca se envían a la IA.
/// </summary>
public static class SensitiveFiles
{
    private static readonly string[] Extensions = [".env", ".pem", ".key", ".pfx", ".p12"];
    private static readonly string[] Prefixes = [".env", "id_rsa", "id_dsa", "id_ecdsa", "id_ed25519", "credentials", "secrets"];

    /// <summary>Lista legible de los patrones excluidos (se muestra en la documentación y al modelo).</summary>
    public static readonly string[] Patterns =
        [".env*", "*.env", "*.pem", "*.key", "*.pfx", "*.p12", "id_rsa*", "id_dsa*", "id_ecdsa*", "id_ed25519*", "credentials*", "secrets*"];

    public static bool IsSensitive(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        var name = path.Replace('\\', '/').Split('/')[^1].ToLowerInvariant();
        return Extensions.Any(name.EndsWith) || Prefixes.Any(name.StartsWith);
    }
}
