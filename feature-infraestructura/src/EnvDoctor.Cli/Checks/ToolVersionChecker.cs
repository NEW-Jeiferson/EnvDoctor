using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

/// <summary>Compara las versiones instaladas con las que pide el proyecto.</summary>
public sealed partial class ToolVersionChecker(ICommandRunner runner) : ICheck
{
    private const string Category = "versiones";

    public IEnumerable<Finding> Run(CheckContext context) =>
        [.. CheckDotnet(context), .. CheckNode(context), .. CheckPython(context)];

    private IEnumerable<Finding> CheckDotnet(CheckContext context)
    {
        var projects = context.OfType("dotnet-project").ToList();
        var pins = context.OfType("dotnet-sdk").ToList();
        if (projects.Count == 0 && pins.Count == 0) yield break;

        var result = runner.Run(AllowedCommand.DotnetSdks);
        var installed = result.Status == CommandStatus.Ok
            ? result.Output.Split('\n').Select(l => ParseVersion(l.Split(' ')[0])).OfType<Version>().ToList()
            : [];
        if (installed.Count == 0)
        {
            yield return new Finding("NET001", Severity.Error, Category,
                "El proyecto usa .NET y no se encontró un SDK instalado.",
                Recommendation: "Instala el SDK de .NET que pide el proyecto.");
            yield break;
        }

        foreach (var pin in pins)
        {
            var (version, rollForward) = ReadGlobalJson(context.Read(pin.Path));
            if (version is null || installed.Any(i => Satisfies(i, version, rollForward))) continue;
            yield return new Finding("NET002", Severity.Error, Category,
                $"global.json pide el SDK de .NET {version} y ninguno instalado lo cumple.", pin.Path,
                $"Instala el SDK {version} o ajusta global.json.");
        }

        var newest = installed.Max(v => v.Major);
        foreach (var project in projects)
        {
            var needed = TargetMajors(context.Read(project.Path)).DefaultIfEmpty(0).Max();
            if (needed <= newest) continue;
            yield return new Finding("NET003", Severity.Error, Category,
                $"El proyecto apunta a .NET {needed} y el SDK más reciente instalado es {newest}.", project.Path,
                $"Instala el SDK de .NET {needed}.");
        }
    }

    private IEnumerable<Finding> CheckNode(CheckContext context)
    {
        var packages = context.OfType("node").ToList();
        if (packages.Count == 0) yield break;

        var result = runner.Run(AllowedCommand.NodeVersion);
        var installed = result.Status == CommandStatus.Ok ? ParseVersion(result.Output.TrimStart('v')) : null;
        if (installed is null)
        {
            yield return new Finding("NODE001", Severity.Error, Category,
                "El proyecto usa Node.js y no se encontró instalado.",
                Recommendation: "Instala Node.js.");
            yield break;
        }

        foreach (var package in packages)
        {
            var range = ReadNodeEngine(context.Read(package.Path));
            if (range is null) continue;
            var match = SimpleRange().Match(range);
            if (!match.Success)
            {
                yield return new Finding("NODE003", Severity.Info, Category,
                    "No se pudo evaluar el rango de Node.js declarado en engines.", package.Path,
                    "Revisa a mano que tu versión de Node.js sea compatible.");
                continue;
            }

            var wanted = ParseVersion(match.Groups["version"].Value)!;
            var ok = match.Groups["op"].Value switch
            {
                ">=" => installed >= wanted,
                "^" => installed.Major == wanted.Major && installed >= wanted,
                "~" => installed.Major == wanted.Major && installed.Minor == wanted.Minor && installed >= wanted,
                _ => SamePrefix(installed, match.Groups["version"].Value)
            };
            if (!ok)
                yield return new Finding("NODE002", Severity.Warning, Category,
                    $"El proyecto pide Node.js {match.Value.Trim()} y está instalado {installed}.", package.Path,
                    "Instala una versión de Node.js compatible.");
        }
    }

    private IEnumerable<Finding> CheckPython(CheckContext context)
    {
        var files = context.OfType("python").ToList();
        if (files.Count == 0) yield break;

        var result = runner.Run(AllowedCommand.PythonVersion);
        var installed = result.Status == CommandStatus.Ok
            ? ParseVersion(result.Output.Split(' ').Last())
            : null;
        if (installed is null)
        {
            yield return new Finding("PY001", Severity.Error, Category,
                "El proyecto usa Python y no se encontró instalado.",
                Recommendation: "Instala Python y agrégalo al PATH.");
            yield break;
        }

        foreach (var file in files.Where(f => f.Path.EndsWith("pyproject.toml", StringComparison.OrdinalIgnoreCase)))
        {
            var match = RequiresPython().Match(context.Read(file.Path) ?? string.Empty);
            if (!match.Success) continue;
            var wanted = ParseVersion(match.Groups["version"].Value)!;
            if (installed < wanted)
                yield return new Finding("PY002", Severity.Warning, Category,
                    $"pyproject.toml pide Python {wanted} o superior y está instalado {installed}.", file.Path,
                    $"Instala Python {wanted} o superior.");
        }
    }

    /// <summary>Convierte "10", "10.0" o "10.0.100-preview" en una versión de tres partes.</summary>
    public static Version? ParseVersion(string text)
    {
        var parts = text.Trim().Split('-', '+')[0].Split('.');
        var numbers = new int[3];
        for (var i = 0; i < Math.Min(parts.Length, 3); i++)
            if (!int.TryParse(parts[i], out numbers[i]) || numbers[i] < 0) return null;
        return new Version(numbers[0], numbers[1], numbers[2]);
    }

    /// <summary>Reglas de rollForward de global.json (sin distinguir versiones preliminares).</summary>
    public static bool Satisfies(Version installed, Version wanted, string? rollForward)
    {
        var sameMinor = installed.Major == wanted.Major && installed.Minor == wanted.Minor;
        return (rollForward ?? "latestPatch").ToLowerInvariant() switch
        {
            "disable" => installed == wanted,
            "feature" or "latestfeature" => sameMinor && installed >= wanted,
            "minor" or "latestminor" => installed.Major == wanted.Major && installed >= wanted,
            "major" or "latestmajor" => installed >= wanted,
            _ => sameMinor && installed.Build / 100 == wanted.Build / 100 && installed >= wanted
        };
    }

    private static bool SamePrefix(Version installed, string wanted)
    {
        var parts = wanted.Split('.').Length;
        var version = ParseVersion(wanted)!;
        return installed.Major == version.Major
            && (parts < 2 || installed.Minor == version.Minor)
            && (parts < 3 || installed.Build == version.Build);
    }

    private static (Version? Version, string? RollForward) ReadGlobalJson(string? json)
    {
        if (json is null) return default;
        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            });
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("sdk", out var sdk)
                || sdk.ValueKind != JsonValueKind.Object) return default;
            var version = Text(sdk, "version");
            return (version is null ? null : ParseVersion(version), Text(sdk, "rollForward"));
        }
        catch (JsonException)
        {
            return default;
        }
    }

    private static string? ReadNodeEngine(string? json)
    {
        if (json is null) return null;
        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("engines", out var engines)
                && engines.ValueKind == JsonValueKind.Object
                    ? Text(engines, "node")
                    : null;
        }
        catch (JsonException)
        {
            return null; // DependencyValidator informa el JSON inválido.
        }
    }

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static IEnumerable<int> TargetMajors(string? xml)
    {
        if (xml is null) return [];
        try
        {
            return XDocument.Parse(xml).Descendants()
                .Where(e => e.Name.LocalName is "TargetFramework" or "TargetFrameworks")
                .SelectMany(e => e.Value.Split(';'))
                .Select(v => ModernFramework().Match(v.Trim()))
                .Where(m => m.Success && int.TryParse(m.Groups[1].Value, out _))
                .Select(m => int.Parse(m.Groups[1].Value))
                .ToList();
        }
        catch (XmlException)
        {
            return []; // DependencyValidator informa el XML inválido.
        }
    }

    [GeneratedRegex(@"^net(\d{1,3})\.\d+")]
    private static partial Regex ModernFramework();

    [GeneratedRegex(@"^\s*(?<op>>=|\^|~|=)?\s*v?(?<version>\d{1,4}(\.\d{1,4}){0,2})(\.x)*\s*$")]
    private static partial Regex SimpleRange();

    [GeneratedRegex(@"^\s*requires-python\s*=\s*[""']\s*>=\s*(?<version>\d{1,4}(\.\d{1,4}){0,2})", RegexOptions.Multiline)]
    private static partial Regex RequiresPython();
}
