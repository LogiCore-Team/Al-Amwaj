using System.ComponentModel.DataAnnotations;
namespace AlAmwaj.Presentation.ViewModels.Admin;

public sealed class AdminProductEditInputViewModel : AdminProductEditorViewModel
{
    [Range(1, int.MaxValue)]
    public int Id { get; set; }
}

public sealed class AdminProductEditViewModel
{
    [Required(ErrorMessage = "بيانات المنتج مطلوبة.")]
    public AdminProductEditInputViewModel Product { get; set; } = new();

    [Required(ErrorMessage = "بيانات تسوية المخزون مطلوبة.")]
    public StockAdjustmentViewModel StockAdjustment { get; set; } = new();
    public IReadOnlyList<StockAdjustmentSizeViewModel> StockSizes { get; set; } = [];
}

public sealed record StockAdjustmentSizeViewModel(string Value, int SizeMl, string Label);

