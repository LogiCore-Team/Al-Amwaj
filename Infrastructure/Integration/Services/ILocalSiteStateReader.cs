using AlAmwaj.Integration.SiteState;
namespace AlAmwaj.Infrastructure.Integration.Services;

public interface ILocalSiteStateReader
{
    Task<LocalSiteStateReadResult> ReadAsync(CancellationToken cancellationToken = default);
}

