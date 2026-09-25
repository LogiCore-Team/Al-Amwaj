using AlAmwaj.Services.Caching.Dtos;
namespace AlAmwaj.Core.Interfaces;

public interface IStorefrontCacheService
{
    Task<HomeShowcaseDto> GetHomeShowcaseAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CategorySummaryDto>> GetCategoriesListAsync(CancellationToken cancellationToken = default);
}

