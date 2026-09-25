namespace AlAmwaj.Infrastructure.BackgroundJobs;

public sealed class ProductRetentionBackgroundService : BackgroundService
{
    private static readonly TimeSpan InitialDelay = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan ExecutionInterval = TimeSpan.FromHours(6);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ProductRetentionBackgroundService> _logger;

    public ProductRetentionBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<ProductRetentionBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(InitialDelay, stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                await RunRetentionAsync(stoppingToken);
                await Task.Delay(ExecutionInterval, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Expected during application shutdown.
        }
    }

    private async Task RunRetentionAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var retentionService = scope.ServiceProvider.GetRequiredService<ProductDeletionService>();
            var result = await retentionService.RunRetentionAsync(cancellationToken);

            _logger.LogInformation(
                "Product retention completed. Snapshots expired: {SnapshotsExpired}; terminal snapshots deleted: {TerminalSnapshotsDeleted}; audit entries deleted: {AuditEntriesDeleted}; quarantines deleted: {QuarantinesDeleted}.",
                result.SnapshotsExpired,
                result.TerminalSnapshotsDeleted,
                result.AuditEntriesDeleted,
                result.QuarantinesDeleted);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Expected during application shutdown.
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Scheduled product and audit retention failed; the next scheduled run will retry.");
        }
    }
}

