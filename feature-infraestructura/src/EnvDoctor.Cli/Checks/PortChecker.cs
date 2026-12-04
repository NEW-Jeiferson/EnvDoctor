using System.Net.NetworkInformation;
using System.Text.RegularExpressions;

/// <summary>Avisa de puertos publicados en Compose que ya están ocupados o repetidos.</summary>
public sealed partial class PortChecker(Func<IReadOnlySet<int>> busyPorts) : ICheck
{
    private const string Category = "puertos";

    public PortChecker() : this(ListeningPorts) { }

    public IEnumerable<Finding> Run(CheckContext context)
    {
        var composes = context.OfType("compose").ToList();
        if (composes.Count == 0) yield break;

        var busy = busyPorts();
        foreach (var file in composes)
        {
            var ports = PublishedPorts(context.Read(file.Path) ?? string.Empty);
            foreach (var group in ports.GroupBy(p => p).OrderBy(g => g.Key))
            {
                if (group.Count() > 1)
                    yield return new Finding("PORT001", Severity.Error, Category,
                        $"El puerto {group.Key} se publica más de una vez.", file.Path,
                        "Usa un puerto distinto para cada servicio.");
                if (busy.Contains(group.Key))
                    yield return new Finding("PORT002", Severity.Warning, Category,
                        $"El puerto {group.Key} ya está en uso en este equipo.", file.Path,
                        "Cierra el proceso que lo usa o cambia el puerto. Si ya levantaste el proyecto, es normal.");
            }
        }
    }

    /// <summary>
    /// Puertos del equipo declarados en las listas "ports:" en formato corto. Usa el valor por
    /// defecto de ${VAR:-5432}. No interpreta rangos ni el formato largo.
    /// </summary>
    public static IReadOnlyList<int> PublishedPorts(string compose)
    {
        var ports = new List<int>();
        int? indent = null;
        foreach (var raw in compose.Split('\n'))
        {
            var line = raw.TrimEnd();
            var content = line.TrimStart();
            if (content.Length == 0 || content.StartsWith('#')) continue;
            var depth = line.Length - content.Length;

            if (indent is not null && (depth < indent || (depth == indent && !content.StartsWith('-'))))
                indent = null;

            if (content == "ports:")
            {
                indent = depth;
                continue;
            }
            if (indent is null || !content.StartsWith('-')) continue;

            var value = Default().Replace(content[1..].Split(" #")[0].Trim().Trim('"', '\''), "${value}");
            var match = Mapping().Match(value);
            if (match.Success && int.TryParse(match.Groups["host"].Value, out var port) && port is > 0 and <= 65535)
                ports.Add(port);
        }
        return ports;
    }

    private static IReadOnlySet<int> ListeningPorts()
    {
        try
        {
            return IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Select(e => e.Port).ToHashSet();
        }
        catch (NetworkInformationException)
        {
            return new HashSet<int>();
        }
    }

    [GeneratedRegex(@"\$\{[A-Za-z_][A-Za-z0-9_]*:?-(?<value>[^}]*)\}")]
    private static partial Regex Default();

    [GeneratedRegex(@"^((\d{1,3}(\.\d{1,3}){3}|\[[0-9a-fA-F:]+\]):)?(?<host>\d{1,5}):\d{1,5}(/(tcp|udp))?$")]
    private static partial Regex Mapping();
}
