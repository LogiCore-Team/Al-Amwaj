using System.Text.Json.Serialization;
namespace AlAmwaj.Application.Services;

public enum ProductDeletionResultCode
{
    Success,
    ProductNotFound,
    BlockedByOrders,
    BlockedBySales,
    AlreadyDeleted,
    SnapshotFailure,
    StorageFailure,
    ConcurrencyFailure,
    UnknownFailure
}

public sealed record ProductDeletionResult(
    ProductDeletionResultCode Code,
    Guid? SnapshotId = null,
    DateTimeOffset? ExpiresAtUtc = null);

public enum ProductUndoResultCode
{
    Success,
    SnapshotNotFound,
    AlreadyRestored,
    Expired,
    ProductIdConflict,
    CategoryMissing,
    RestorationFailed,
    ConcurrencyFailure,
    UnknownFailure
}

public sealed record ProductUndoResult(ProductUndoResultCode Code, int? ProductId = null);

public sealed record ProductRetentionResult(
    int SnapshotsExpired,
    int TerminalSnapshotsDeleted,
    int AuditEntriesDeleted,
    int QuarantinesDeleted);

public sealed record ProductDeletionState(
    int Id,
    int CategoryId,
    string Name,
    string NormalizedName,
    string? Company,
    string? Description,
    decimal YemeniPrice,
    decimal SaudiPrice,
    bool IsActive,
    decimal Price,
    int StockQuantity,
    string StockUnit,
    int? VolumeMl,
    bool IsRetailEnabled,
    string? ImageUrl,
    DateTime? CreatedAt,
    string? Brand,
    int TotalSold,
    DateTime? SalesLastUpdatedAt,
    IReadOnlyList<ProductDeletionImageState> Images,
    IReadOnlyList<ProductDeletionRetailPriceState> RetailPrices);

public sealed record ProductDeletionImageState(
    long Id,
    string ImageReference,
    short DisplayOrder,
    bool IsPrimary);

public sealed record ProductDeletionRetailPriceState(
    int Id,
    int SizeMl,
    decimal Price,
    bool IsActive);

