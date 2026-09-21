using System.ComponentModel.DataAnnotations;

namespace AlAmwaj.Models.Admin;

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

    [Display(Name = "الكمية")]
    [Required(ErrorMessage = "الكمية مطلوبة.")]
    [Range(0, 1000000, ErrorMessage = "يجب أن تكون الكمية بين 0 و1,000,000.")]
    public int? Stockquantity { get; set; }

    [Display(Name = "الوحدة")]
    [Required(ErrorMessage = "الوحدة مطلوبة.")]
    [RegularExpression("^(Piece|Ml)$", ErrorMessage = "وحدة المخزون المحددة غير صالحة.")]
    public string? StockUnit { get; set; } = "Piece";

    [Display(Name = "حجم العبوة")]
    [Range(1, 1000000, ErrorMessage = "يجب أن يكون حجم العبوة بين 1 و1,000,000 مل.")]
    public int? VolumeMl { get; set; }

    public bool IsRetailEnabled { get; set; }
    public List<AdminProductCreateRetailPriceInput> RetailPrices { get; set; } = [];

    [StringLength(150, ErrorMessage = "يجب ألا يتجاوز اسم الماركة 150 حرفاً.")]
    public string? Brand { get; set; }

    public AdminProductImagesInputViewModel ProductImages { get; set; } = new();
}

public sealed class AdminProductCreateViewModel : AdminProductEditorViewModel;

public sealed class AdminProductCreateRetailPriceInput
{
    public int? Id { get; set; }

    [Display(Name = "حجم التجزئة")]
    [Range(1, 1000000, ErrorMessage = "يجب أن يكون حجم التجزئة بين 1 و1,000,000 مل.")]
    public int? SizeMl { get; set; }

    [Display(Name = "سعر التجزئة")]
    [Range(typeof(decimal), "0.01", "1000000", ErrorMessage = "يجب أن يكون سعر التجزئة بين 0.01 و1,000,000.")]
    public decimal? Price { get; set; }

    public bool IsActive { get; set; } = true;
}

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
