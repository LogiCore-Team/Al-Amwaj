using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
namespace AlAmwaj.Application.Services.Caching;

public sealed class CacheInvalidationService : ICacheInvalidationService
{
    private readonly IMemoryCache _cache;
    private readonly IOutputCacheStore _outputCacheStore;
    private readonly ILogger<CacheInvalidationService> _logger;

    private long _homeVersion = 1;
    private long _catalogVersion = 1;
    private long _categoriesVersion = 1;

    public CacheInvalidationService(
        IMemoryCache cache,
        IOutputCacheStore outputCacheStore,
        ILogger<CacheInvalidationService> logger)
    {
        _cache = cache;
        _outputCacheStore = outputCacheStore;
        _logger = logger;
    }

    public long HomeVersion => Volatile.Read(ref _homeVersion);
    public long CatalogVersion => Volatile.Read(ref _catalogVersion);
    public long CategoriesVersion => Volatile.Read(ref _categoriesVersion);

    public void InvalidateHomeShowcase()
    {
        Interlocked.Increment(ref _homeVersion);
        _cache.Remove(StorefrontCacheKeys.HomeShowcase);
        EvictOutputCacheTag(StorefrontCacheKeys.HomeOutputTag);
        _logger.LogInformation("Cache invalidated: HomeShowcase (New version: {Version}).", HomeVersion);
    }

    public void InvalidateCatalogMetadata()
    {
        Interlocked.Increment(ref _catalogVersion);
        _cache.Remove(StorefrontCacheKeys.CatalogMetadata);
        EvictOutputCacheTag(StorefrontCacheKeys.HomeOutputTag);
        _logger.LogInformation("Cache invalidated: CatalogMetadata (New version: {Version}).", CatalogVersion);
    }

    public void InvalidateCategoriesList()
    {
        Interlocked.Increment(ref _categoriesVersion);
        _cache.Remove(StorefrontCacheKeys.CategoriesList);
        EvictOutputCacheTag(StorefrontCacheKeys.HomeOutputTag);
        _logger.LogInformation("Cache invalidated: CategoriesList (New version: {Version}).", CategoriesVersion);
    }

    public void InvalidateStoreSettings()
    {
        _cache.Remove(StorefrontCacheKeys.StoreSettings);
        _cache.Remove(StorefrontCacheKeys.FooterSettings);
        EvictOutputCacheTag(StorefrontCacheKeys.HomeOutputTag);
        _logger.LogInformation("Cache invalidated: StoreSettings and FooterSettings.");
    }

    public void InvalidateAll()
    {
        InvalidateHomeShowcase();
        InvalidateCatalogMetadata();
        InvalidateCategoriesList();
        InvalidateStoreSettings();
        _logger.LogInformation("Cache invalidated: ALL storefront caches purged.");
    }

    private void EvictOutputCacheTag(string tag)
    {
        try
        {
            var task = _outputCacheStore.EvictByTagAsync(tag, default);
            if (!task.IsCompletedSuccessfully)
            {
                task.AsTask().GetAwaiter().GetResult();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to evict OutputCache tag {Tag}.", tag);
        }
    }
}

