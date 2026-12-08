using EnvDoctor.Api.Ai;
using EnvDoctor.Api.Contracts;
using EnvDoctor.Api.Data;
using EnvDoctor.Api.Health;
using EnvDoctor.Api.Services;
using Microsoft.EntityFrameworkCore;

const string WebCorsPolicy = "web";

var builder = WebApplication.CreateBuilder(args);

// Límite global del cuerpo de las peticiones (el informe pesa mucho menos de 1 MB).
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = ReportContract.MaxBodyBytes);

// PostgreSQL: ConnectionStrings:Default sin contraseña + POSTGRES_PASSWORD del entorno.
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseNpgsql(DatabaseConnection.Build(builder.Configuration)));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ProjectService>();
builder.Services.AddScoped<ScanService>();
builder.Services.AddScoped<ConsentService>();
builder.Services.AddScoped<AssistantService>();

// IA local (RFC-009): Ollama con HttpClient tipado; proveedor, URL y modelo en la sección "Ai", sin clave.
builder.Services.Configure<AiOptions>(builder.Configuration.GetSection(AiOptions.SectionName));
builder.Services.AddHttpClient<IAiClient, OllamaClient>()
    // Si Ollama está apagado o no se encuentra, falla rápido en lugar de esperar todo el tiempo de la respuesta.
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { ConnectTimeout = TimeSpan.FromSeconds(5) });

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

// CORS solo para la web (C). Orígenes configurables en Cors:AllowedOrigins.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddPolicy(WebCorsPolicy, policy => policy
    .WithOrigins(allowedOrigins)
    .WithMethods("GET", "POST", "PUT", "DELETE")
    .WithHeaders("Content-Type")));

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    // Un cuerpo demasiado grande u otra petición mal formada no es un error 500.
    StatusCodeSelector = ex => ex is BadHttpRequestException bad ? bad.StatusCode : StatusCodes.Status500InternalServerError
});
app.UseStatusCodePages();

app.UseCors(WebCorsPolicy);

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

/// <summary>Visible para las pruebas de integración (WebApplicationFactory).</summary>
public partial class Program;
