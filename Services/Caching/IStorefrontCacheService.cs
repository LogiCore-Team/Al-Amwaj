using AlAmwaj.Services.Caching.Dtos;

namespace AlAmwaj.Services.Caching;

public interface IStorefrontCacheService
{
    Task<HomeShowcaseDto> GetHomeShowcaseAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CategorySummaryDto>> GetCategoriesListAsync(CancellationToken cancellationToken = default);
}
