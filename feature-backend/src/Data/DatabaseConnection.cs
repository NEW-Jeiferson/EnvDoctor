using Npgsql;

namespace EnvDoctor.Api.Data;

/// <summary>
/// Arma la cadena de conexión: el resto de parámetros sale de ConnectionStrings:Default
/// y la contraseña solo de la variable de entorno POSTGRES_PASSWORD (nunca de un archivo).
/// </summary>
public static class DatabaseConnection
{
    public const string PasswordVariable = "POSTGRES_PASSWORD";

    public static string Build(IConfiguration configuration)
    {
        var builder = new NpgsqlConnectionStringBuilder(
            configuration.GetConnectionString("Default") ?? string.Empty);

        var password = Environment.GetEnvironmentVariable(PasswordVariable);
        if (!string.IsNullOrEmpty(password))
        {
            builder.Password = password;
        }

        return builder.ConnectionString;
    }
}
