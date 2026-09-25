using Microsoft.EntityFrameworkCore;
using AlAmwaj.Integration.SiteState;
using AlAmwaj.Models;
namespace AlAmwaj.Infrastructure.Integration.Services;

public sealed class LocalSiteStateReader : ILocalSiteStateReader
{
    private readonly NeondbContext _context;

    public LocalSiteStateReader(NeondbContext context)
    {
        _context = context;
    }

    public async Task<LocalSiteStateReadResult> ReadAsync(
        CancellationToken cancellationToken = default)
    {
        var entity = await _context.LocalSiteStateSnapshots
            .AsNoTracking()
            .SingleOrDefaultAsync(
                candidate => candidate.SiteId == SiteStateContractV1.SiteId,
                cancellationToken);

        return entity is null
            ? LocalSiteStateReadResult.Missing
            : LocalSiteStateReadResult.Found(entity.ToContract());
    }
}

