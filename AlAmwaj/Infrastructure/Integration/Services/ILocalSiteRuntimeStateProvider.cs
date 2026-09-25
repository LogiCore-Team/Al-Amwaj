using AlAmwaj.Integration.SiteState;
namespace AlAmwaj.Infrastructure.Integration.Services;

public interface ILocalSiteRuntimeStateProvider
{
    Task<LocalSiteStateReadResult> ReadAsync(CancellationToken cancellationToken = default);
    SiteStateSnapshotV1? CurrentSnapshot { get; }
}

