using System.ComponentModel.DataAnnotations;
namespace AlAmwaj.Presentation.ViewModels.Admin;

public abstract class AdminProductEditorViewModel
{
    [Display(Name = "التصنيف")]
    [Required(ErrorMessage = "التصنيف مطلوب.")]
    [Range(1, int.MaxValue, ErrorMessage = "التصنيف مطلوب.")]
    public int? Categoryid { get; set; }

    [Display(Name = "اسم المنتج")]
    [Required(ErrorMessage = "اسم المنتج مطلوب.")]
    [StringLength(255, ErrorMessage = "يجب ألا يتجاوز اسم المنتج 255 حرفاً.")]
    public string? Name { get; set; }

    [Display(Name = "الشركة")]
    [StringLength(150, ErrorMessage = "يجب ألا يتجاوز اسم الشركة 150 حرفاً.")]
    public string? Company { get; set; }

    [Display(Name = "الوصف")]
    public string? Description { get; set; }

    [Display(Name = "السعر بالريال اليمني")]
    [Required(ErrorMessage = "السعر بالريال اليمني مطلوب.")]
    [Range(typeof(decimal), "0.01", "9999999999999999.99", ErrorMessage = "أدخل سعراً يمنياً موجباً ومتوافقاً مع منزلتين عشريتين.")]
    public decimal? YemeniPrice { get; set; }

    [Display(Name = "السعر بالريال السعودي")]
    [Required(ErrorMessage = "السعر بالريال السعودي مطلوب.")]
    [Range(typeof(decimal), "0.01", "9999999999999999.99", ErrorMessage = "أدخل سعراً سعودياً موجباً ومتوافقاً مع منزلتين عشريتين.")]
    public decimal? SaudiPrice { get; set; }

    [Display(Name = "نشط")]
    public bool IsActive { get; set; } = true;

    public AdminProductImagesInputViewModel ProductImages { get; set; } = new();
}

public sealed class AdminProductCreateViewModel : AdminProductEditorViewModel;

public sealed class AdminProductImagesInputViewModel
{
    public List<IFormFile> NewImages { get; set; } = [];
    public List<long> RetainedImageIds { get; set; } = [];
    public List<long> RemovedImageIds { get; set; } = [];
    public string? ImageOrder { get; set; }
    public string? PrimaryImageKey { get; set; }
    public IReadOnlyList<AdminProductExistingImageViewModel> ExistingImages { get; set; } = [];
}

public sealed record AdminProductExistingImageViewModel(long Id, string ImageReference, short DisplayOrder, bool IsPrimary);

