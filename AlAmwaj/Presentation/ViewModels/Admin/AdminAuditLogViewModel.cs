namespace AlAmwaj.Presentation.ViewModels.Admin;

public sealed class AdminAuditLogViewModel
{
    public AdminAuditLogFilters Filters { get; init; } = new();
    public PagedResult<AdminAuditLogItemViewModel> Entries { get; init; } = new();
    public IReadOnlyList<AdminAuditFilterOption> ActionOptions { get; init; } = [];
    public IReadOnlyList<AdminAuditFilterOption> OutcomeOptions { get; init; } = [];
    public bool HasActiveFilters => Filters.From.HasValue || Filters.To.HasValue ||
        Filters.ActorUserId.HasValue || Filters.EntityId.HasValue ||
        !string.IsNullOrWhiteSpace(Filters.Action) || !string.IsNullOrWhiteSpace(Filters.Outcome);
}

public sealed class AdminAuditLogFilters
{
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
    public int? ActorUserId { get; init; }
    public string? Action { get; init; }
    public int? EntityId { get; init; }
    public string? Outcome { get; init; }
}

public sealed record AdminAuditFilterOption(string Value, string Label);

public sealed class AdminAuditLogItemViewModel
{
    public long Id { get; init; }
    public DateTimeOffset OccurredAt { get; init; }
    public int? ActorUserId { get; init; }
    public string ActorDisplay { get; init; } = null!;
    public string ActionCode { get; init; } = null!;
    public string ActionLabel { get; init; } = null!;
    public string EntityTypeCode { get; init; } = null!;
    public string EntityLabel { get; init; } = null!;
    public int? EntityId { get; init; }
    public string OutcomeCode { get; init; } = null!;
    public string OutcomeLabel { get; init; } = null!;
    public string OutcomeTone { get; init; } = "neutral";
    public Guid? SnapshotCorrelationId { get; init; }
    public IReadOnlyList<AdminAuditContextItemViewModel> ContextItems { get; init; } = [];
}

public sealed record AdminAuditContextItemViewModel(string Label, string Value);

