using System.Text.RegularExpressions;

namespace EnvDoctor.Api.Security;

/// <summary>
/// Enmascara secretos en texto libre antes de guardarlo, enviarlo a la IA o escribirlo en logs.
/// El valor original nunca se conserva: solo se devuelve el texto ya enmascarado.
/// </summary>
public static partial class SecretMasker
{
    public const string Mask = "[OCULTO]";

    // Bloques PEM de claves privadas.
    [GeneratedRegex(@"-----BEGIN [A-Z0-9 ]*PRIVATE KEY-----[\s\S]*?(-----END [A-Z0-9 ]*PRIVATE KEY-----|$)", RegexOptions.None, 250)]
    private static partial Regex PemPrivateKey();

    // Claves con prefijo conocido: sk-..., AKIA/ASIA..., ghp_/gho_/ghu_/ghs_/ghr_..., github_pat_..., xox?-...
    [GeneratedRegex(@"\b(sk-[A-Za-z0-9_\-]{16,}|(AKIA|ASIA)[0-9A-Z]{16}|gh[pousr]_[A-Za-z0-9]{20,}|github_pat_[A-Za-z0-9_]{20,}|xox[abpr]-[A-Za-z0-9\-]{10,})", RegexOptions.None, 250)]
    private static partial Regex PrefixedKey();

    // Tokens JWT (cabecera.carga.firma en base64url).
    [GeneratedRegex(@"\beyJ[A-Za-z0-9_\-]{5,}\.eyJ[A-Za-z0-9_\-]{5,}\.[A-Za-z0-9_\-]{5,}", RegexOptions.None, 250)]
    private static partial Regex Jwt();

    // Credenciales dentro de una URL: esquema://usuario:clave@host
    [GeneratedRegex(@"(?<prefix>[A-Za-z][A-Za-z0-9+.\-]*://[^/\s:@]+:)(?<value>[^@\s/]+)(?=@)", RegexOptions.None, 250)]
    private static partial Regex UrlCredentials();

    // Asignaciones: password=..., Pwd=...;, api_key: "...", "token": "...", SECRET_KEY=...
    [GeneratedRegex(
        @"(?<key>[""']?[A-Za-z0-9_.\-]*(password|passwd|pwd|secret|token|api[_\-]?key|access[_\-]?key|private[_\-]?key|client[_\-]?secret)[A-Za-z0-9_.\-]*[""']?\s*[:=]\s*)(?<quote>[""']?)(?<value>[^\s""';,&]+)",
        RegexOptions.IgnoreCase, 250)]
    private static partial Regex Assignment();

    /// <summary>Devuelve el texto con los secretos reemplazados por [OCULTO]. Acepta null.</summary>
    public static string? MaskOrNull(string? text) => text is null ? null : MaskText(text);

    public static string MaskText(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }

        try
        {
            var result = PemPrivateKey().Replace(text, Mask);
            result = PrefixedKey().Replace(result, Mask);
            result = Jwt().Replace(result, Mask);
            result = UrlCredentials().Replace(result, m => m.Groups["prefix"].Value + Mask);
            result = Assignment().Replace(result, m =>
                m.Groups["value"].Value == Mask
                    ? m.Value
                    : m.Groups["key"].Value + m.Groups["quote"].Value + Mask);
            return result;
        }
        catch (RegexMatchTimeoutException)
        {
            // Ante una entrada patológica se oculta todo: es preferible perder el texto a filtrar un secreto.
            return Mask;
        }
    }

    /// <summary>Indica si el texto contiene algo que se enmascararía.</summary>
    public static bool ContainsSecret(string? text) =>
        !string.IsNullOrEmpty(text) && MaskText(text) != text;
}
