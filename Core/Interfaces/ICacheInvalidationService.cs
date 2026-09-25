namespace AlAmwaj.Core.Interfaces;

public interface ICacheInvalidationService
{
    void InvalidateHomeShowcase();
    void InvalidateCatalogMetadata();
    void InvalidateCategoriesList();
    void InvalidateStoreSettings();
    void InvalidateAll();

    long HomeVersion { get; }
    long CatalogVersion { get; }
    long CategoriesVersion { get; }
}

