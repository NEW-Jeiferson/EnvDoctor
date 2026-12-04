/// <summary>Lo que recibe cada comprobación: los archivos detectados y una lectura limitada.</summary>
public sealed class CheckContext(PathGuard guard, IReadOnlyList<DetectedFile> files)
{
    public const int MaxFileBytes = 1024 * 1024;

    public IReadOnlyList<DetectedFile> Files { get; } = files;

    public IEnumerable<DetectedFile> OfType(string type) => Files.Where(f => f.Type == type);

    /// <summary>Indica si existe un archivo dentro de la carpeta elegida.</summary>
    public bool Exists(string relativePath) =>
        guard.IsInside(relativePath) && File.Exists(Path.Combine(guard.Root, relativePath));

    /// <summary>Texto del archivo, o null si está fuera de la carpeta, es muy grande o no se puede leer.</summary>
    public string? Read(string relativePath)
    {
        if (!Exists(relativePath)) return null;
        try
        {
            var full = Path.Combine(guard.Root, relativePath);
            return new FileInfo(full).Length > MaxFileBytes ? null : File.ReadAllText(full);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Ruta de un archivo vecino (misma carpeta), con / como separador.</summary>
    public static string Sibling(string relativePath, string name)
    {
        var slash = relativePath.LastIndexOf('/');
        return slash < 0 ? name : relativePath[..(slash + 1)] + name;
    }
}

public interface ICheck
{
    IEnumerable<Finding> Run(CheckContext context);
}
