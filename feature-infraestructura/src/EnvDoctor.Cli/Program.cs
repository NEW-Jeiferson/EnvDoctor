using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

if (args.Length != 1)
{
    Console.Error.WriteLine("Uso: envdoctor <carpeta-del-proyecto>");
    return 2;
}

try
{
    var scan = new ProjectScanner(new ConfigFileDetector()).Scan(args[0]);
    var guard = new PathGuard(args[0]);
    var runner = new SafeCommandRunner(guard.Root);
    var engine = new RuleEngine(
    [
        new ToolVersionChecker(runner),
        new DependencyValidator(),
        new DockerChecker(runner),
        new PortChecker()
    ]);
    var report = ReportBuilder.Build(scan, engine.Run(new CheckContext(guard, scan.Files)));
    var options = new JsonSerializerOptions
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };
    Console.OutputEncoding = new UTF8Encoding(false);
    Console.WriteLine(JsonSerializer.Serialize(report, options));
    return 0;
}
catch (DirectoryNotFoundException e)
{
    Console.Error.WriteLine(e.Message);
    return 1;
}
