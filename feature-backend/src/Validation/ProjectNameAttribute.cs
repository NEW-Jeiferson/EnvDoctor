using System.ComponentModel.DataAnnotations;

namespace EnvDoctor.Api.Validation;

/// <summary>
/// El nombre del proyecto es solo el nombre de la carpeta: sin separadores de ruta,
/// sin ":" ni caracteres de control, y distinto de "." y "..".
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ProjectNameAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null)
        {
            return ValidationResult.Success;
        }

        if (value is not string name || !IsSafe(name))
        {
            return new ValidationResult(
                "projectName debe ser solo el nombre de la carpeta, sin / \\ : ni ..",
                [validationContext.MemberName ?? "projectName"]);
        }

        return ValidationResult.Success;
    }

    public static bool IsSafe(string name) =>
        !string.IsNullOrWhiteSpace(name)
        && name != "." && name != ".."
        && name.Trim() == name
        && !name.Contains('/') && !name.Contains('\\') && !name.Contains(':')
        && !name.Any(char.IsControl);
}
