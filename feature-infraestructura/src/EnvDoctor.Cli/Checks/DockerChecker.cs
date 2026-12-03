using System.Text.RegularExpressions;

/// <summary>Comprueba Docker y revisa Dockerfile y Compose sin construir ni ejecutar nada.</summary>
public sealed partial class DockerChecker(ICommandRunner runner) : ICheck
{
    private const string Category = "docker";

    public IEnumerable<Finding> Run(CheckContext context)
    {
        var dockerfiles = context.OfType("dockerfile").ToList();
        var composes = context.OfType("compose").ToList();
        if (dockerfiles.Count == 0 && composes.Count == 0) yield break;

        var result = runner.Run(AllowedCommand.DockerServerVersion);
        if (result.Status == CommandStatus.NotFound)
            yield return new Finding("DOCK001", Severity.Warning, Category,
                "El proyecto usa Docker y no se encontró instalado.",
                Recommendation: "Instala Docker Desktop o Docker Engine.");
        else if (result.Status != CommandStatus.Ok)
            yield return new Finding("DOCK002", Severity.Warning, Category,
                "Docker está instalado y su servicio no responde.",
                Recommendation: "Abre Docker Desktop o inicia el servicio de Docker.");

        foreach (var file in dockerfiles)
        {
            var text = context.Read(file.Path);
            if (text is null) continue;

            var stages = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var found = false;
            var floating = new List<string>();
            foreach (Match match in From().Matches(text))
            {
                found = true;
                var image = match.Groups["image"].Value;
                var isStage = stages.Contains(image);
                if (match.Groups["stage"].Success) stages.Add(match.Groups["stage"].Value);
                if (isStage || image.Contains('$') || image.Contains('@')
                    || image.Equals("scratch", StringComparison.OrdinalIgnoreCase)) continue;

                var name = image[(image.LastIndexOf('/') + 1)..];
                if (!name.Contains(':') || name.EndsWith(":latest", StringComparison.Ordinal))
                    floating.Add(name);
            }

            if (!found)
                yield return new Finding("DOCK003", Severity.Error, Category,
                    "El Dockerfile no tiene ninguna instrucción FROM.", file.Path,
                    "Agrega la imagen base con FROM.");
            if (floating.Count > 0)
                yield return new Finding("DOCK004", Severity.Warning, Category,
                    $"Imágenes base sin versión fija: {string.Join(", ", floating.Distinct().Take(5))}.", file.Path,
                    "Indica una etiqueta de versión concreta en FROM.");
        }

        foreach (var file in composes)
        {
            // Nunca se incluye el valor encontrado: solo se avisa que existe.
            if (LiteralPassword().IsMatch(context.Read(file.Path) ?? string.Empty))
                yield return new Finding("DOCK005", Severity.Warning, Category,
                    "El archivo Compose parece tener una contraseña escrita directamente.", file.Path,
                    "Pásala con una variable de entorno, por ejemplo ${POSTGRES_PASSWORD}.");
        }
    }

    [GeneratedRegex(@"^[ \t]*FROM[ \t]+(--\S+[ \t]+)*(?<image>\S+)([ \t]+AS[ \t]+(?<stage>\S+))?",
        RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    private static partial Regex From();

    [GeneratedRegex(@"^[ \t]*(-[ \t]*)?[""']?[A-Za-z0-9_]*PASSWORD[""']?[ \t]*[:=][ \t]*(?![ \t]|\$|[""']\$|[""']{2}|#)\S+",
        RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    private static partial Regex LiteralPassword();
}
