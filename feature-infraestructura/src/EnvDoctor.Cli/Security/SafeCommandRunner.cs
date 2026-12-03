using System.ComponentModel;
using System.Diagnostics;

/// <summary>Únicos comandos que EnvDoctor puede ejecutar. Los argumentos son fijos.</summary>
public enum AllowedCommand
{
    DotnetSdks,
    NodeVersion,
    PythonVersion,
    DockerServerVersion
}

public enum CommandStatus
{
    Ok,
    NotFound,
    Failed,
    TimedOut
}

public sealed record CommandResult(CommandStatus Status, string Output = "");

public interface ICommandRunner
{
    CommandResult Run(AllowedCommand command);
}

/// <summary>
/// Ejecuta solo los comandos de la lista, sin shell y con límite de tiempo. Nada sale del proyecto
/// analizado: ni el nombre del programa, ni los argumentos, ni la carpeta de trabajo.
/// </summary>
public sealed class SafeCommandRunner : ICommandRunner
{
    private readonly string _excludedRoot;
    private readonly TimeSpan _timeout;

    public SafeCommandRunner(string excludedRoot, TimeSpan? timeout = null)
    {
        _excludedRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(excludedRoot));
        _timeout = timeout ?? TimeSpan.FromSeconds(10);
    }

    public CommandResult Run(AllowedCommand command)
    {
        var (program, arguments) = Describe(command);
        var executable = Resolve(program, Environment.GetEnvironmentVariable("PATH"), _excludedRoot);
        if (executable is null) return new CommandResult(CommandStatus.NotFound);

        var info = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            // Fuera del proyecto: así un global.json ajeno no altera el resultado.
            WorkingDirectory = AppContext.BaseDirectory
        };
        foreach (var argument in arguments) info.ArgumentList.Add(argument);

        try
        {
            using var process = Process.Start(info);
            if (process is null) return new CommandResult(CommandStatus.Failed);
            process.StandardInput.Close();
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();

            if (!process.WaitForExit(_timeout) || !Task.WaitAll([output, error], _timeout))
            {
                process.Kill(entireProcessTree: true);
                return new CommandResult(CommandStatus.TimedOut);
            }

            return process.ExitCode == 0
                ? new CommandResult(CommandStatus.Ok, output.Result.Trim())
                : new CommandResult(CommandStatus.Failed);
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException or IOException)
        {
            return new CommandResult(CommandStatus.Failed);
        }
    }

    private static (string Program, string[] Arguments) Describe(AllowedCommand command) => command switch
    {
        AllowedCommand.DotnetSdks => ("dotnet", ["--list-sdks"]),
        AllowedCommand.NodeVersion => ("node", ["--version"]),
        AllowedCommand.PythonVersion => (OperatingSystem.IsWindows() ? "python" : "python3", ["--version"]),
        AllowedCommand.DockerServerVersion => ("docker", ["version", "--format", "{{.Server.Version}}"]),
        _ => throw new ArgumentOutOfRangeException(nameof(command))
    };

    /// <summary>
    /// Busca el programa en el PATH, ignorando rutas relativas y cualquier carpeta del proyecto
    /// analizado, para que no se ejecute un binario colocado dentro de él.
    /// </summary>
    public static string? Resolve(string program, string? path, string excludedRoot)
    {
        var fileName = OperatingSystem.IsWindows() ? program + ".exe" : program;
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(excludedRoot));

        foreach (var entry in (path ?? string.Empty).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            if (!Path.IsPathFullyQualified(entry)) continue;
            var directory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(entry));
            if (directory.Equals(root, comparison)
                || directory.StartsWith(root + Path.DirectorySeparatorChar, comparison)) continue;

            var candidate = Path.Combine(directory, fileName);
            if (File.Exists(candidate)) return candidate;
        }
        return null;
    }
}
