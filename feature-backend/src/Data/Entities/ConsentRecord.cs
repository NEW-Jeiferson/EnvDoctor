namespace EnvDoctor.Api.Data.Entities;

/// <summary>
/// Consentimiento de un proyecto para enviar sus hallazgos (enmascarados) a un proveedor de IA.
/// Hay como máximo un registro por proyecto; revocar no lo borra, deja la fecha de revocación.
/// </summary>
public class ConsentRecord
{
    public const int ProviderMaxLength = 50;

    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public Project? Project { get; set; }

    public bool Granted { get; set; }
    /// <summary>Proveedor para el que se otorgó (si cambia el proveedor, hay que volver a consentir).</summary>
    public required string Provider { get; set; }
    public DateTimeOffset? GrantedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
