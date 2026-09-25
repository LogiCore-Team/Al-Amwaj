using AlAmwaj.Models;
namespace AlAmwaj.Presentation.ViewModels.Admin;

public class AdminProductTrashViewModel
{
    public PagedResult<Product> Products { get; init; } = new();
    public IReadOnlyList<Category> Categories { get; init; } = Array.Empty<Category>();
    public int TotalArchivedProducts { get; init; }
}

