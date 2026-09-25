using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using AlAmwaj.Integration.Capabilities;
using AlAmwaj.Models;
namespace AlAmwaj.Infrastructure.Integration.Services;

internal sealed class CapabilityRuntimeInitializer(
    IServiceScopeFactory scopeFactory,
    ICapabilitySnapshotV1JsonParser parser,
    ICapabilityRuntimePublisher runtime,
    ILocalCapabilityRuntimeState runtimeState,
    IOptions<CapabilityIntegrationOptions> options,
    TimeProvider timeProvider,
    ILogger<CapabilityRuntimeInitializer> logger) : BackgroundService
{
    private static readonly TimeSpan SyncInterval = TimeSpan.FromSeconds(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // 1. Initial immediate load at startup
        await CheckDatabaseSnapshotAsync(isStartup: true, stoppingToken);

        // 2. Periodic reactive database sync loop to detect updates committed by other instances (e.g. Render/Local webhook)
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(SyncInterval, timeProvider, stoppingToken);
                await CheckDatabaseSnapshotAsync(isStartup: false, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Capability periodic database sync encountered an error; will retry in next cycle.");
            }
        }
    }

    private async Task CheckDatabaseSnapshotAsync(bool isStartup, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<NeondbContext>();
            var stored = await context.LocalCapabilitySnapshots.AsNoTracking()
                .SingleOrDefaultAsync(x => x.SiteId == options.Value.SiteId, cancellationToken);

            if (stored is null)
            {
                if (isStartup && runtimeState.Current is null)
                {
                    runtime.Report(CapabilityHealthStatus.NoSnapshot);
                }
                return;
            }

            var current = runtimeState.Current;
            // If already loaded in memory and DB does not have a newer revision, nothing to do
            if (current is not null && stored.Revision <= current.Revision)
            {
                return;
            }

            var parsed = parser.Parse(System.Text.Encoding.UTF8.GetBytes(stored.SnapshotJson));
            if (parsed.Snapshot is null)
            {
                if (isStartup || current is null)
                {
                    runtime.Report(CapabilityHealthStatus.InvalidSnapshot);
                }
                return;
            }

            var hash = CapabilitySnapshotCanonicalizer.Hash(parsed.Snapshot);
            if (stored.PayloadSha256.Length != hash.Length ||
                !System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(stored.PayloadSha256, hash))
            {
                if (isStartup || current is null)
                {
                    runtime.Report(CapabilityHealthStatus.InvalidSnapshot);
                }
                return;
            }

            runtime.Publish(parsed.Snapshot);
            logger.LogInformation(
                "Capability snapshot synchronized from database; site {SiteId}; revision {Revision}.",
                options.Value.SiteId,
                parsed.Snapshot.Revision);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            if (isStartup && runtimeState.Current is null)
            {
                runtime.Report(CapabilityHealthStatus.StorageFailure);
                logger.LogWarning(exception, "Capability runtime initialization is degraded; permissive baseline remains active.");
            }
            else
            {
                logger.LogDebug(exception, "Capability periodic check failed temporarily.");
            }
        }
    }
}

