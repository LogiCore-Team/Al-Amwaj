using AlAmwaj.Integration.SiteState;

namespace AlAmwaj.Services.Integration;

public interface ILocalSiteStateReader
{
    Task<LocalSiteStateReadResult> ReadAsync(CancellationToken cancellationToken = default);
}
