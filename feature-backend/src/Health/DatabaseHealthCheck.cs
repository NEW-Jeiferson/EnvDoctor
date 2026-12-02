using EnvDoctor.Api.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace EnvDoctor.Api.Health;

/// <summary>Comprueba que PostgreSQL responde.</summary>
public class DatabaseHealthCheck(AppDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        await db.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy("Base de datos disponible.")
            : HealthCheckResult.Unhealthy("No se pudo conectar a la base de datos.");
}
