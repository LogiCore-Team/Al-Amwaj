using System.Data;
using System.Text.Json;
using AlAmwaj.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
namespace AlAmwaj.Application.Services;

public sealed class ProductDeletionService
{
    public const short CurrentSnapshotVersion = 1;
    public const string RecoverableState = "Recoverable";
    public const string RestoredState = "Restored";
    public const string ExpiredState = "Expired";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly NeondbContext _context;
    private readonly Image _imageStorage;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ProductDeletionService> _logger;

    public ProductDeletionService(
        NeondbContext context,
        Image imageStorage,
        TimeProvider timeProvider,
        ILogger<ProductDeletionService> logger)
    {
        _context = context;
        _imageStorage = imageStorage;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<ProductDeletionResult> DeleteAsync(
        int productId,
        int? actorUserId,
        CancellationToken cancellationToken = default)
    {
        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            var snapshotId = Guid.NewGuid();
            List<string>? imageReferences = null;
            var quarantined = false;

            await using var transaction = await _context.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);
            try
            {
                if (!await LockProductAsync(productId, transaction, cancellationToken))
                {
                    var existingSnapshot = await _context.ProductDeletionSnapshots.AsNoTracking()
                        .Where(snapshot => snapshot.DeletedProductId == productId)
                        .OrderByDescending(snapshot => snapshot.CreatedAtUtc)
                        .Select(snapshot => (Guid?)snapshot.Id)
                        .FirstOrDefaultAsync(cancellationToken);
                    await transaction.RollbackAsync(cancellationToken);
                    return existingSnapshot.HasValue
                        ? new ProductDeletionResult(ProductDeletionResultCode.AlreadyDeleted, existingSnapshot)
                        : new ProductDeletionResult(ProductDeletionResultCode.ProductNotFound);
                }

                var product = await _context.Products
                    .Include(candidate => candidate.ProductImages)
                    .Include(candidate => candidate.RetailPrices)
                    .SingleAsync(candidate => candidate.Id == productId, cancellationToken);

                var blockedByOrders = await _context.Orderitems.AsNoTracking()
                    .AnyAsync(item => item.Productid == productId, cancellationToken);
                var blockedBySales = await _context.SaleItems.AsNoTracking()
                    .AnyAsync(item => item.ProductId == productId, cancellationToken);
                if (blockedByOrders || blockedBySales)
                {
                    _context.AuditEntries.Add(CreateAudit(
                        actorUserId,
                        "ProductDelete",
                        productId,
                        blockedByOrders ? "BlockedByOrders" : "BlockedBySales",
                        null,
                        new { blockedByOrders, blockedBySales }));
                    await _context.SaveChangesAsync(cancellationToken);
                    await transaction.CommitAsync(cancellationToken);
                    return new ProductDeletionResult(blockedByOrders
                        ? ProductDeletionResultCode.BlockedByOrders
                        : ProductDeletionResultCode.BlockedBySales);
                }

                ProductDeletionState capturedState;
                string capturedJson;
                try
                {
                    capturedState = Capture(product);
                    ValidateCapturedState(capturedState);
                    capturedJson = JsonSerializer.Serialize(capturedState, JsonOptions);
                }
                catch (Exception exception)
                {
                    _logger.LogWarning(exception, "Could not capture deletion snapshot for Product {ProductId}.", productId);
                    await transaction.RollbackAsync(cancellationToken);
                    return new ProductDeletionResult(ProductDeletionResultCode.SnapshotFailure);
                }

                imageReferences = capturedState.Images.Select(image => image.ImageReference).ToList();
                if (imageReferences.Count > 0)
                {
                    var storageResult = _imageStorage.QuarantineProductImages(snapshotId, imageReferences);
                    if (!storageResult.Succeeded)
                    {
                        await transaction.RollbackAsync(cancellationToken);
                        return new ProductDeletionResult(ProductDeletionResultCode.StorageFailure);
                    }
                    quarantined = true;
                }

                var now = _timeProvider.GetUtcNow();
                var expiresAt = now.AddHours(24);
                _context.ProductDeletionSnapshots.Add(new ProductDeletionSnapshot
                {
                    Id = snapshotId,
                    DeletedProductId = product.Id,
                    SnapshotVersion = CurrentSnapshotVersion,
                    CapturedState = capturedJson,
                    CreatedAtUtc = now,
                    ExpiresAtUtc = expiresAt,
                    RestorationState = RecoverableState
                });
                _context.AuditEntries.Add(CreateAudit(
                    actorUserId,
                    "ProductDelete",
                    product.Id,
                    "Success",
                    snapshotId,
                    new { expiresAtUtc = expiresAt }));
                _context.Products.Remove(product);
                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return new ProductDeletionResult(ProductDeletionResultCode.Success, snapshotId, expiresAt);
            }
            catch (DbUpdateException exception) when (IsHistoricalReferenceConflict(exception))
            {
                await transaction.RollbackAsync(cancellationToken);
                RestoreQuarantineAfterRollback(snapshotId, imageReferences, quarantined);
                _context.ChangeTracker.Clear();
                return new ProductDeletionResult(ProductDeletionResultCode.ConcurrencyFailure);
            }
            catch (DbUpdateException exception) when (IsSnapshotFailure(exception))
            {
                await transaction.RollbackAsync(cancellationToken);
                RestoreQuarantineAfterRollback(snapshotId, imageReferences, quarantined);
                _context.ChangeTracker.Clear();
                return new ProductDeletionResult(ProductDeletionResultCode.SnapshotFailure);
            }
            catch (Exception exception)
            {
                await transaction.RollbackAsync(cancellationToken);
                RestoreQuarantineAfterRollback(snapshotId, imageReferences, quarantined);
                _context.ChangeTracker.Clear();
                _logger.LogError(exception, "Product deletion failed for Product {ProductId}.", productId);
                return new ProductDeletionResult(ProductDeletionResultCode.UnknownFailure);
            }
        });
    }

    public async Task<ProductUndoResult> UndoAsync(
        Guid snapshotId,
        int? actorUserId,
        CancellationToken cancellationToken = default)
    {
        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            ProductDeletionState? state = null;
            var filesRestored = false;
            await using var transaction = await _context.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);
            try
            {
                if (!await LockSnapshotAsync(snapshotId, transaction, cancellationToken))
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return new ProductUndoResult(ProductUndoResultCode.SnapshotNotFound);
                }

                var snapshot = await _context.ProductDeletionSnapshots
                    .SingleAsync(candidate => candidate.Id == snapshotId, cancellationToken);
                if (snapshot.RestorationState == RestoredState)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return new ProductUndoResult(ProductUndoResultCode.AlreadyRestored, snapshot.DeletedProductId);
                }

                var now = _timeProvider.GetUtcNow();
                if (snapshot.RestorationState != RecoverableState || now >= snapshot.ExpiresAtUtc)
                {
                    if (snapshot.RestorationState == RecoverableState)
                    {
                        snapshot.RestorationState = ExpiredState;
                        _context.AuditEntries.Add(CreateAudit(actorUserId, "ProductUndo", snapshot.DeletedProductId, "Expired", snapshot.Id));
                        await _context.SaveChangesAsync(cancellationToken);
                        await transaction.CommitAsync(cancellationToken);
                    }
                    else
                    {
                        await transaction.RollbackAsync(cancellationToken);
                    }
                    return new ProductUndoResult(ProductUndoResultCode.Expired, snapshot.DeletedProductId);
                }

                try
                {
                    state = JsonSerializer.Deserialize<ProductDeletionState>(snapshot.CapturedState, JsonOptions);
                    if (state == null || snapshot.SnapshotVersion != CurrentSnapshotVersion)
                        throw new JsonException("Unsupported Product deletion snapshot.");
                    ValidateCapturedState(state);
                }
                catch (Exception exception)
                {
                    _logger.LogWarning(exception, "Product snapshot {SnapshotId} could not be deserialized.", snapshotId);
                    await AuditFailedUndoAsync(snapshot, actorUserId, "InvalidSnapshot", cancellationToken);
                    await transaction.CommitAsync(cancellationToken);
                    return new ProductUndoResult(ProductUndoResultCode.RestorationFailed, snapshot.DeletedProductId);
                }

                if (await _context.Products.AsNoTracking().AnyAsync(product => product.Id == state.Id, cancellationToken))
                {
                    await AuditFailedUndoAsync(snapshot, actorUserId, "ProductIdConflict", cancellationToken);
                    await transaction.CommitAsync(cancellationToken);
                    return new ProductUndoResult(ProductUndoResultCode.ProductIdConflict, state.Id);
                }

                if (!await _context.Categories.AsNoTracking().AnyAsync(category => category.Id == state.CategoryId, cancellationToken))
                {
                    await AuditFailedUndoAsync(snapshot, actorUserId, "CategoryMissing", cancellationToken);
                    await transaction.CommitAsync(cancellationToken);
                    return new ProductUndoResult(ProductUndoResultCode.CategoryMissing, state.Id);
                }

                var references = state.Images.Select(image => image.ImageReference).ToList();
                if (references.Count > 0)
                {
                    if (!_imageStorage.ProductQuarantineContains(snapshot.Id, references))
                    {
                        await AuditFailedUndoAsync(snapshot, actorUserId, "MissingImage", cancellationToken);
                        await transaction.CommitAsync(cancellationToken);
                        return new ProductUndoResult(ProductUndoResultCode.RestorationFailed, state.Id);
                    }

                    var storageResult = _imageStorage.RestoreQuarantinedProductImages(snapshot.Id, references);
                    if (!storageResult.Succeeded)
                    {
                        await transaction.RollbackAsync(cancellationToken);
                        return new ProductUndoResult(ProductUndoResultCode.RestorationFailed, state.Id);
                    }
                    filesRestored = true;
                }

                var primaryReference = state.Images.SingleOrDefault(image => image.IsPrimary)?.ImageReference;
                var product = new Product
                {
                    Id = state.Id,
                    Categoryid = state.CategoryId,
                    Name = state.Name,
                    Company = state.Company,
                    Description = state.Description,
                    Price = state.YemeniPrice,
                    YemeniPrice = state.YemeniPrice,
                    SaudiPrice = state.SaudiPrice,
                    IsActive = state.IsActive,
                    Stockquantity = state.StockQuantity,
                    StockUnit = state.StockUnit,
                    VolumeMl = state.VolumeMl,
                    IsRetailEnabled = state.IsRetailEnabled,
                    Imageurl = primaryReference,
                    Createdat = state.CreatedAt,
                    Brand = state.Brand,
                    TotalSold = state.TotalSold,
                    SalesLastUpdatedAt = state.SalesLastUpdatedAt
                };
                foreach (var image in state.Images)
                {
                    product.ProductImages.Add(new ProductImage
                    {
                        Id = image.Id,
                        ImageReference = image.ImageReference,
                        DisplayOrder = image.DisplayOrder,
                        IsPrimary = image.IsPrimary
                    });
                }
                foreach (var retailPrice in state.RetailPrices)
                {
                    product.RetailPrices.Add(new ProductRetailPrice
                    {
                        Id = retailPrice.Id,
                        SizeMl = retailPrice.SizeMl,
                        Price = retailPrice.Price,
                        IsActive = retailPrice.IsActive
                    });
                }

                _context.Products.Add(product);
                snapshot.RestorationState = RestoredState;
                snapshot.RestoredAtUtc = now;
                _context.AuditEntries.Add(CreateAudit(actorUserId, "ProductUndo", state.Id, "Success", snapshot.Id));
                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return new ProductUndoResult(ProductUndoResultCode.Success, state.Id);
            }
            catch (DbUpdateException exception) when (IsProductIdentityConflict(exception))
            {
                await transaction.RollbackAsync(cancellationToken);
                RequarantineAfterRollback(snapshotId, state, filesRestored);
                _context.ChangeTracker.Clear();
                return new ProductUndoResult(ProductUndoResultCode.ProductIdConflict, state?.Id);
            }
            catch (DbUpdateException exception)
            {
                await transaction.RollbackAsync(cancellationToken);
                RequarantineAfterRollback(snapshotId, state, filesRestored);
                _context.ChangeTracker.Clear();
                _logger.LogWarning(exception, "Product Undo database operation failed for snapshot {SnapshotId}.", snapshotId);
                return new ProductUndoResult(ProductUndoResultCode.ConcurrencyFailure, state?.Id);
            }
            catch (Exception exception)
            {
                await transaction.RollbackAsync(cancellationToken);
                RequarantineAfterRollback(snapshotId, state, filesRestored);
                _context.ChangeTracker.Clear();
                _logger.LogError(exception, "Product Undo failed for snapshot {SnapshotId}.", snapshotId);
                return new ProductUndoResult(ProductUndoResultCode.UnknownFailure, state?.Id);
            }
        });
    }

    public async Task<ProductRetentionResult> RunRetentionAsync(CancellationToken cancellationToken = default)
    {
        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            var now = _timeProvider.GetUtcNow();
            var terminalCutoff = now.AddDays(-30);
            var auditCutoff = now.AddMonths(-1);
            var quarantinesDeleted = 0;

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            var expired = await _context.ProductDeletionSnapshots
                .Where(snapshot => snapshot.RestorationState == RecoverableState && snapshot.ExpiresAtUtc <= now)
                .ToListAsync(cancellationToken);
            foreach (var snapshot in expired)
            {
                snapshot.RestorationState = ExpiredState;
                if (_imageStorage.DeleteProductQuarantine(snapshot.Id))
                    quarantinesDeleted++;
            }

            var terminal = await _context.ProductDeletionSnapshots
                .Where(snapshot =>
                    snapshot.RestorationState != RecoverableState &&
                    ((snapshot.RestoredAtUtc != null && snapshot.RestoredAtUtc <= terminalCutoff) ||
                     (snapshot.RestoredAtUtc == null && snapshot.ExpiresAtUtc <= terminalCutoff)))
                .ToListAsync(cancellationToken);
            var terminalToDelete = terminal.Where(snapshot => _imageStorage.DeleteProductQuarantine(snapshot.Id)).ToList();
            quarantinesDeleted += terminalToDelete.Count;
            _context.ProductDeletionSnapshots.RemoveRange(terminalToDelete);

            var auditEntriesDeleted = await _context.AuditEntries
                .Where(entry => entry.OccurredAtUtc <= auditCutoff)
                .ExecuteDeleteAsync(cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new ProductRetentionResult(expired.Count, terminalToDelete.Count, auditEntriesDeleted, quarantinesDeleted);
        });
    }

    private async Task AuditFailedUndoAsync(
        ProductDeletionSnapshot snapshot,
        int? actorUserId,
        string outcome,
        CancellationToken cancellationToken)
    {
        _context.AuditEntries.Add(CreateAudit(actorUserId, "ProductUndo", snapshot.DeletedProductId, outcome, snapshot.Id));
        await _context.SaveChangesAsync(cancellationToken);
    }

    private AuditEntry CreateAudit(
        int? actorUserId,
        string action,
        int productId,
        string outcome,
        Guid? snapshotId,
        object? context = null) => new()
    {
        ActorUserId = actorUserId,
        Action = action,
        EntityType = "Product",
        EntityIdentifier = productId.ToString(System.Globalization.CultureInfo.InvariantCulture),
        Outcome = outcome,
        OccurredAtUtc = _timeProvider.GetUtcNow(),
        Context = context == null ? null : JsonSerializer.Serialize(context, JsonOptions),
        SnapshotCorrelationId = snapshotId
    };

    private static ProductDeletionState Capture(Product product) => new(
        product.Id,
        product.Categoryid,
        product.Name,
        product.NormalizedName,
        product.Company,
        product.Description,
        product.YemeniPrice,
        product.SaudiPrice,
        product.IsActive,
        product.Price,
        product.Stockquantity,
        product.StockUnit,
        product.VolumeMl,
        product.IsRetailEnabled,
        product.Imageurl,
        product.Createdat,
        product.Brand,
        product.TotalSold,
        product.SalesLastUpdatedAt,
        product.ProductImages.OrderBy(image => image.DisplayOrder)
            .Select(image => new ProductDeletionImageState(image.Id, image.ImageReference, image.DisplayOrder, image.IsPrimary)).ToList(),
        product.RetailPrices.OrderBy(price => price.Id)
            .Select(price => new ProductDeletionRetailPriceState(price.Id, price.SizeMl, price.Price, price.IsActive)).ToList());

    private static void ValidateCapturedState(ProductDeletionState state)
    {
        if (state.Id <= 0 || state.CategoryId <= 0 || string.IsNullOrWhiteSpace(state.Name) ||
            state.YemeniPrice <= 0 || state.SaudiPrice <= 0 ||
            state.Images.Count > 3 ||
            state.Images.Count(image => image.IsPrimary) != (state.Images.Count == 0 ? 0 : 1) ||
            state.Images.Select(image => image.DisplayOrder).Distinct().Count() != state.Images.Count ||
            state.Images.Any(image => image.DisplayOrder is < 1 or > 3 || string.IsNullOrWhiteSpace(image.ImageReference)))
        {
            throw new InvalidDataException("The Product aggregate cannot produce a valid deletion snapshot.");
        }
    }

    private async Task<bool> LockProductAsync(int productId, IDbContextTransaction transaction, CancellationToken cancellationToken)
    {
        await using var command = ((NpgsqlConnection)_context.Database.GetDbConnection()).CreateCommand();
        command.Transaction = (NpgsqlTransaction)transaction.GetDbTransaction();
        command.CommandText = "SELECT id FROM products WHERE id = @product_id FOR UPDATE";
        command.Parameters.AddWithValue("product_id", productId);
        return await command.ExecuteScalarAsync(cancellationToken) != null;
    }

    private async Task<bool> LockSnapshotAsync(Guid snapshotId, IDbContextTransaction transaction, CancellationToken cancellationToken)
    {
        await using var command = ((NpgsqlConnection)_context.Database.GetDbConnection()).CreateCommand();
        command.Transaction = (NpgsqlTransaction)transaction.GetDbTransaction();
        command.CommandText = "SELECT id FROM product_deletion_snapshots WHERE id = @snapshot_id FOR UPDATE";
        command.Parameters.AddWithValue("snapshot_id", snapshotId);
        return await command.ExecuteScalarAsync(cancellationToken) != null;
    }

    private void RestoreQuarantineAfterRollback(Guid snapshotId, IReadOnlyList<string>? references, bool quarantined)
    {
        if (!quarantined || references == null)
            return;
        var result = _imageStorage.RollBackProductQuarantine(snapshotId, references);
        if (!result.Succeeded)
            _logger.LogCritical("Product images could not be restored after deletion rollback for snapshot {SnapshotId}.", snapshotId);
    }

    private void RequarantineAfterRollback(Guid snapshotId, ProductDeletionState? state, bool filesRestored)
    {
        if (!filesRestored || state == null)
            return;
        var result = _imageStorage.RequarantineRestoredProductImages(snapshotId, state.Images.Select(image => image.ImageReference));
        if (!result.Succeeded)
            _logger.LogCritical("Product images could not be re-quarantined after Undo rollback for snapshot {SnapshotId}.", snapshotId);
    }

    private static bool IsHistoricalReferenceConflict(DbUpdateException exception) =>
        exception.InnerException is PostgresException postgres &&
        postgres.SqlState is PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.RestrictViolation &&
        postgres.ConstraintName is "fk_product_order" or "fk_sale_items_product";

    private static bool IsSnapshotFailure(DbUpdateException exception) =>
        exception.InnerException is PostgresException postgres &&
        (string.Equals(postgres.TableName, "product_deletion_snapshots", StringComparison.OrdinalIgnoreCase) ||
         postgres.ConstraintName?.Contains("product_deletion_snapshots", StringComparison.OrdinalIgnoreCase) == true);

    private static bool IsProductIdentityConflict(DbUpdateException exception) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "products_pkey"
        };
}

