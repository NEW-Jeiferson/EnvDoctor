using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

/// <summary>Busca inconsistencias entre las dependencias declaradas y los archivos de bloqueo.</summary>
public sealed class DependencyValidator : ICheck
{
    private const string Category = "dependencias";
    private static readonly string[] Sections = ["dependencies", "devDependencies"];

    public IEnumerable<Finding> Run(CheckContext context) =>
    [
        .. context.OfType("node").SelectMany(f => CheckPackage(context, f.Path)),
        .. context.OfType("python").SelectMany(f => CheckRequirements(context, f.Path)),
        .. context.OfType("dotnet-project").SelectMany(f => CheckProject(context, f.Path))
    ];

    private static IEnumerable<Finding> CheckPackage(CheckContext context, string path)
    {
        var text = context.Read(path);
        if (text is null) yield break;

        using var package = TryParse(text);
        if (package is null)
        {
            yield return new Finding("DEP001", Severity.Error, Category,
                "package.json no es un JSON válido.", path, "Corrige la sintaxis del archivo.");
            yield break;
        }

        var declared = Dependencies(package.RootElement);
        if (declared.Count == 0) yield break;

        var lockPath = CheckContext.Sibling(path, "package-lock.json");
        if (!context.Exists(lockPath))
        {
            if (context.Exists(CheckContext.Sibling(path, "yarn.lock"))
                || context.Exists(CheckContext.Sibling(path, "pnpm-lock.yaml"))
                || package.RootElement.TryGetProperty("workspaces", out _)) yield break;
            yield return new Finding("DEP002", Severity.Warning, Category,
                "Hay dependencias declaradas y no existe un archivo de bloqueo junto a package.json.", path,
                "Ejecuta npm install y guarda package-lock.json en el repositorio.");
            yield break;
        }

        var lockText = context.Read(lockPath);
        if (lockText is null) yield break; // por ejemplo, supera el límite de lectura

        using var locked = TryParse(lockText);
        if (locked is null)
        {
            yield return new Finding("DEP003", Severity.Error, Category,
                "package-lock.json no es un JSON válido.", lockPath, "Vuelve a generarlo con npm install.");
            yield break;
        }

        // El formato 2 y 3 guarda en packages[""] lo que declaraba package.json.
        if (!locked.RootElement.TryGetProperty("packages", out var packages)
            || packages.ValueKind != JsonValueKind.Object
            || !packages.TryGetProperty("", out var root)) yield break;

        var recorded = Dependencies(root);
        var different = declared.Keys.Union(recorded.Keys)
            .Where(name => declared.GetValueOrDefault(name) != recorded.GetValueOrDefault(name))
            .Order(StringComparer.Ordinal)
            .ToList();
        if (different.Count > 0)
            yield return new Finding("DEP004", Severity.Warning, Category,
                $"package-lock.json no coincide con package.json en: {string.Join(", ", different.Take(10))}"
                + (different.Count > 10 ? $" y {different.Count - 10} más." : "."), lockPath,
                "Ejecuta npm install para actualizar el archivo de bloqueo.");
    }

    private static IEnumerable<Finding> CheckRequirements(CheckContext context, string path)
    {
        if (!path.EndsWith("requirements.txt", StringComparison.OrdinalIgnoreCase)) yield break;

        var unpinned = (context.Read(path) ?? string.Empty).Split('\n')
            .Select(l => l.Split('#')[0].Split(';')[0].Trim())
            .Count(l => l.Length > 0 && !l.StartsWith('-') && !l.Contains("==") && !l.Contains('@'));
        if (unpinned > 0)
            yield return new Finding("DEP005", Severity.Info, Category,
                $"Hay {unpinned} dependencias de Python sin versión fija.", path,
                "Fija las versiones con == para que todos instalen lo mismo.");
    }

    private static IEnumerable<Finding> CheckProject(CheckContext context, string path)
    {
        var text = context.Read(path);
        if (text is null) yield break;

        XDocument? document = null;
        try { document = XDocument.Parse(text); }
        catch (XmlException) { }
        if (document is null)
        {
            yield return new Finding("DEP006", Severity.Error, Category,
                "El archivo de proyecto no es un XML válido.", path, "Corrige la sintaxis del archivo.");
            yield break;
        }

        var floating = document.Descendants()
            .Where(e => e.Name.LocalName == "PackageReference")
            .Count(e => ((string?)e.Attribute("Version"))?.Contains('*') == true);
        if (floating > 0)
            yield return new Finding("DEP007", Severity.Warning, Category,
                $"Hay {floating} paquetes NuGet con versión flotante (*).", path,
                "Usa una versión exacta para que la compilación sea repetible.");
    }

    private static JsonDocument? TryParse(string text)
    {
        try
        {
            var document = JsonDocument.Parse(text);
            if (document.RootElement.ValueKind == JsonValueKind.Object) return document;
            document.Dispose();
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static Dictionary<string, string> Dependencies(JsonElement root)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        if (root.ValueKind != JsonValueKind.Object) return result;
        foreach (var section in Sections)
            if (root.TryGetProperty(section, out var entries) && entries.ValueKind == JsonValueKind.Object)
                foreach (var entry in entries.EnumerateObject())
                    result[entry.Name] = entry.Value.ToString();
        return result;
    }
}
