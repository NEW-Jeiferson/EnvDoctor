using System.ComponentModel.DataAnnotations;

namespace EnvDoctor.Api.Contracts;

/// <summary>Estado del consentimiento de un proyecto (GET/PUT/DELETE /api/projects/{id}/consent).</summary>
public sealed record ConsentDto(
    Guid ProjectId,
    bool Granted,
    string? Provider,
    string CurrentProvider,
    DateTimeOffset? GrantedAt,
    DateTimeOffset? RevokedAt);

/// <summary>Pregunta al asistente (POST /api/scans/{id}/assistant).</summary>
public sealed class AssistantQuestionDto
{
    public const int MaxQuestionLength = 1000;

    [Required]
    [StringLength(MaxQuestionLength, MinimumLength = 3)]
    public string? Question { get; init; }
}

public sealed record CitationDto(string FindingId, string? File);

/// <summary>Respuesta del asistente: solo con citas que existen en el escaneo.</summary>
public sealed record AssistantAnswerDto(string Answer, IReadOnlyList<CitationDto> Citations, int DiscardedCitations);
