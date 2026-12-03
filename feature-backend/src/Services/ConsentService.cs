using EnvDoctor.Api.Ai;
using EnvDoctor.Api.Contracts;
using EnvDoctor.Api.Data;
using EnvDoctor.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace EnvDoctor.Api.Services;

/// <summary>
/// Consentimiento por proyecto para enviar hallazgos enmascarados al proveedor de IA configurado.
/// Sin consentimiento vigente para ese proveedor, el asistente no llama a la IA.
/// </summary>
public class ConsentService(AppDbContext db, IAiClient ai, TimeProvider clock)
{
    /// <summary>Estado actual, o null si el proyecto no existe.</summary>
    public async Task<ConsentDto?> GetAsync(Guid projectId, CancellationToken ct)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == projectId, ct))
        {
            return null;
        }

        var consent = await db.Consents.AsNoTracking().SingleOrDefaultAsync(c => c.ProjectId == projectId, ct);
        return ToDto(projectId, consent);
    }

    /// <summary>Otorga el consentimiento para el proveedor configurado. Null si el proyecto no existe.</summary>
    public async Task<ConsentDto?> GrantAsync(Guid projectId, CancellationToken ct)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == projectId, ct))
        {
            return null;
        }

        var now = clock.GetUtcNow();
        var consent = await db.Consents.SingleOrDefaultAsync(c => c.ProjectId == projectId, ct);
        if (consent is null)
        {
            consent = new ConsentRecord { Id = Guid.NewGuid(), ProjectId = projectId, Provider = ai.Provider };
            db.Consents.Add(consent);
        }

        consent.Granted = true;
        consent.Provider = ai.Provider;
        consent.GrantedAt = now;
        consent.RevokedAt = null;
        consent.UpdatedAt = now;
        await db.SaveChangesAsync(ct);

        return ToDto(projectId, consent);
    }

    /// <summary>Revoca el consentimiento. Null si el proyecto no existe.</summary>
    public async Task<ConsentDto?> RevokeAsync(Guid projectId, CancellationToken ct)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == projectId, ct))
        {
            return null;
        }

        var consent = await db.Consents.SingleOrDefaultAsync(c => c.ProjectId == projectId, ct);
        if (consent is not null && consent.Granted)
        {
            var now = clock.GetUtcNow();
            consent.Granted = false;
            consent.RevokedAt = now;
            consent.UpdatedAt = now;
            await db.SaveChangesAsync(ct);
        }

        return ToDto(projectId, consent);
    }

    /// <summary>True solo si hay consentimiento vigente para el proveedor que está configurado ahora.</summary>
    public Task<bool> HasConsentAsync(Guid projectId, CancellationToken ct) =>
        db.Consents.AnyAsync(c => c.ProjectId == projectId && c.Granted && c.Provider == ai.Provider, ct);

    private ConsentDto ToDto(Guid projectId, ConsentRecord? consent) => new(
        projectId,
        consent is { Granted: true } && consent.Provider == ai.Provider,
        consent?.Provider,
        ai.Provider,
        consent?.GrantedAt,
        consent?.RevokedAt);
}
