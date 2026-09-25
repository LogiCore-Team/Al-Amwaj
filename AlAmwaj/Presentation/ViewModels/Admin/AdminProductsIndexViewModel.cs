namespace AlAmwaj.Presentation.ViewModels.Admin;

public sealed class AdminProductsIndexViewModel
{
    public PagedResult<AdminProductListItemViewModel> Products { get; init; } = new();
    public string Search { get; init; } = string.Empty;
    public int? CategoryId { get; init; }
    public string Status { get; init; } = string.Empty;
    public IReadOnlyList<AdminProductCategoryOptionViewModel> Categories { get; init; } = Array.Empty<AdminProductCategoryOptionViewModel>();
    public int TotalProducts { get; init; }
    public int ActiveProducts { get; init; }
    public int InactiveProducts { get; init; }
}

public sealed class AdminProductCategoryOptionViewModel
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
}

public sealed class AdminProductListItemViewModel
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Company { get; init; }
    public string CategoryName { get; init; } = string.Empty;
    public decimal YemeniPrice { get; init; }
    public decimal SaudiPrice { get; init; }
    public int StockQuantity { get; init; }
    public bool IsActive { get; init; }
    public string? PrimaryImageReference { get; init; }
}

