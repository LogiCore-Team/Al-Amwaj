namespace AlAmwaj.Core.Entities;

public sealed class AuditEntry
{
    public long Id { get; set; }

    public int? ActorUserId { get; set; }

    public string Action { get; set; } = null!;

    public string EntityType { get; set; } = null!;

    public string EntityIdentifier { get; set; } = null!;

    public string Outcome { get; set; } = null!;

    public DateTimeOffset OccurredAtUtc { get; set; }

    public string? Context { get; set; }

    public Guid? SnapshotCorrelationId { get; set; }
}

