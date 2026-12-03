using EnvDoctor.Api.Contracts;
using EnvDoctor.Api.Data;
using EnvDoctor.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EnvDoctor.Api.Services;

public class ProjectService(AppDbContext db)
{
    public async Task<IReadOnlyList<ProjectDto>> ListAsync(CancellationToken ct) =>
        await db.Projects
            .AsNoTracking()
            .OrderByDescending(p => p.LastScanAt)
            .ThenBy(p => p.Name)
            .Select(p => new ProjectDto(p.Id, p.Name, p.CreatedAt, p.LastScanAt, p.Scans.Count))
            .ToListAsync(ct);

    /// <summary>
    /// Devuelve el proyecto con ese nombre o lo crea. Si otra petición lo crea al mismo
    /// tiempo (violación del índice único), se vuelve a leer.
    /// </summary>
    public async Task<Project> GetOrCreateAsync(string name, DateTimeOffset now, CancellationToken ct)
    {
        var existing = await db.Projects.SingleOrDefaultAsync(p => p.Name == name, ct);
        if (existing is not null)
        {
            return existing;
        }

        var project = new Project { Id = Guid.NewGuid(), Name = name, CreatedAt = now };
        db.Projects.Add(project);
        try
        {
            await db.SaveChangesAsync(ct);
            return project;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.Entry(project).State = EntityState.Detached;
            return await db.Projects.SingleAsync(p => p.Name == name, ct);
        }
    }
}
