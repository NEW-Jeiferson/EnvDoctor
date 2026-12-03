using EnvDoctor.Api.Ai;
using EnvDoctor.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EnvDoctor.Api.Tests.Support;

/// <summary>
/// API en memoria: base de datos EF InMemory (una por fábrica) y cliente de IA falso.
/// No necesita PostgreSQL ni clave de IA.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = "envdoctor-tests-" + Guid.NewGuid();

    public FakeAiClient Ai { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(_databaseName));

            services.RemoveAll<IAiClient>();
            services.AddSingleton<IAiClient>(Ai);
        });
    }
}
