using AlAmwaj.Integration.SiteState;

namespace AlAmwaj.Services.Integration;

public interface ILocalSiteRuntimeStateProvider
{
    Task<LocalSiteStateReadResult> ReadAsync(CancellationToken cancellationToken = default);
}
