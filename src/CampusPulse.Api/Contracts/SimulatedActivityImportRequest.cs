using System.ComponentModel.DataAnnotations;

namespace CampusPulse.Api.Contracts;

public sealed class SimulatedActivityImportRequest
{
    [Required]
    [MinLength(1)]
    [MaxLength(500)]
    public List<SimulatedActivityRequest> Events { get; init; } = [];
}

public sealed class SimulatedActivityRequest
{
    [Required]
    [NotEmptyGuid]
    public Guid? StudentId { get; init; }

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string ExternalEventId { get; init; } = string.Empty;

    [Required]
    [StringLength(80, MinimumLength = 1)]
    public string ActivityType { get; init; } = string.Empty;

    [StringLength(200)]
    public string? ResourceTitle { get; init; }

    [Required]
    public DateTimeOffset? OccurredAtUtc { get; init; }
}
