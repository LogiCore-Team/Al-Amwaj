namespace AlAmwaj.Core.Entities;

public sealed class ProductDeletionSnapshot
{
    public Guid Id { get; set; }

    public int DeletedProductId { get; set; }

    public short SnapshotVersion { get; set; }

    public string CapturedState { get; set; } = null!;

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset ExpiresAtUtc { get; set; }

    public string RestorationState { get; set; } = null!;

    public DateTimeOffset? RestoredAtUtc { get; set; }
}

