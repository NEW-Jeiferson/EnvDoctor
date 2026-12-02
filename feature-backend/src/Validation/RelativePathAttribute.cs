using System.ComponentModel.DataAnnotations;

namespace EnvDoctor.Api.Validation;

/// <summary>
/// Exige una ruta relativa con "/" que no salga de la carpeta del proyecto:
/// sin raíz, sin unidad, sin "\", sin segmentos "." o ".." y sin caracteres de control.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class RelativePathAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null)
        {
            return ValidationResult.Success;
        }

        if (value is not string path || !IsSafe(path))
        {
            var member = validationContext.MemberName ?? "path";
            return new ValidationResult(
                "Debe ser una ruta relativa con / dentro del proyecto (sin raíz, \\, : ni ..).",
                [member]);
        }

        return ValidationResult.Success;
    }

    public static bool IsSafe(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || path.StartsWith('/'))
        {
            return false;
        }

        if (path.Contains('\\') || path.Contains(':') || path.Any(char.IsControl))
        {
            return false;
        }

        return path.Split('/').All(segment => segment.Length > 0 && segment != "." && segment != "..");
    }
}
