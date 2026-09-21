using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using AlAmwaj.Core.Capabilities;
using AlAmwaj.Filters;
using AlAmwaj.Models;
using AlAmwaj.Models.Admin;
using AlAmwaj.Services;
using AlAmwaj.Services.Caching;
using Npgsql;
using System.Security.Claims;

namespace AlAmwaj.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Developer")]
[ServiceFilter(typeof(SiteStatusFilterAdmin))]
public class ProductsController : Controller
{
    private const string DeletedProductImagePath = "/images/products/6389130_camera_interface_movie_picture_zoom_icon.png";
    private const string DeletedProductImagePathLegacy = "images/products/6389130_camera_interface_movie_picture_zoom_icon.png";

    private readonly ProductService _productService;
    private readonly NeondbContext _context;
    private readonly Image _imageService;
    private readonly IInventoryService _inventoryService;
    private readonly IBestSellerService _bestSellerService;
    private readonly ProductCatalogService _catalogService;
    private readonly ICacheInvalidationService _invalidationService;
    private readonly ILogger<ProductsController> _logger;
    private readonly ICapabilityEvaluator _capabilityEvaluator;
    private readonly ProductDeletionService _productDeletionService;

    public ProductsController(
        ProductService productService,
        NeondbContext context,
        Image imageService,
        IInventoryService inventoryService,
        IBestSellerService bestSellerService,
        ProductCatalogService catalogService,
        ICacheInvalidationService invalidationService,
        ILogger<ProductsController> logger,
        ICapabilityEvaluator capabilityEvaluator,
        ProductDeletionService productDeletionService)
    {
        _productService = productService;
        _context = context;
        _imageService = imageService;
        _inventoryService = inventoryService;
        _bestSellerService = bestSellerService;
        _catalogService = catalogService;
        _invalidationService = invalidationService;
        _logger = logger;
        _capabilityEvaluator = capabilityEvaluator;
        _productDeletionService = productDeletionService;
    }

    public async Task<IActionResult> Index(string? search, int page = 1, int pageSize = 10)
    {
        if (!IsEnabled(CapabilityFeatureCodes.ProductView))
            return Forbid();

        if (!IsEnabled(CapabilityFeatureCodes.ProductSearchFilter))
            search = null;

        var filteredQuery = _context.Products.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
            filteredQuery = filteredQuery.Where(p =>
                p.Name.Contains(search) ||
                (!string.IsNullOrWhiteSpace(p.Description) && p.Description.Contains(search)) ||
                (!string.IsNullOrWhiteSpace(p.Brand) && p.Brand.Contains(search)) ||
                (p.Category != null && p.Category.Name.Contains(search)));
        }

        var model = new AdminProductsIndexViewModel
        {
            Products = await PagedResult<AdminProductListItemViewModel>.CreateAsync(
                filteredQuery
                    .OrderByDescending(p => p.Createdat)
                    .ThenBy(p => p.Name)
                    .ThenBy(p => p.Id)
                    .Select(p => new AdminProductListItemViewModel
                    {
                        Id = p.Id,
                        Name = p.Name,
                        Company = p.Company,
                        CategoryName = p.Category.Name,
                        YemeniPrice = p.YemeniPrice,
                        SaudiPrice = p.SaudiPrice,
                        StockQuantity = p.Stockquantity,
                        IsActive = p.IsActive,
                        PrimaryImageReference = p.ProductImages
                            .Where(image => image.IsPrimary)
                            .OrderBy(image => image.DisplayOrder)
                            .Select(image => image.ImageReference)
                            .FirstOrDefault()
                    }),
                page,
                pageSize),
            Search = search ?? string.Empty
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Developer")]
    public async Task<IActionResult> RefreshBestSellers(string? returnUrl = null)
    {
        if (!IsEnabled(CapabilityFeatureCodes.ProductEdit))
            return Forbid();

        _logger.LogInformation("Admin user {AdminUser} initiated a manual Best Sellers refresh.", User.Identity?.Name);

        var result = await _bestSellerService.RefreshBestSellersAsync(HttpContext.RequestAborted);

        if (result.Success)
        {
            _invalidationService.InvalidateHomeShowcase();
            TempData["Success"] = $"تم تحديث قائمة الأكثر مبيعاً بنجاح ({result.TotalUnitsSold} وحدة مباعة خلال آخر {BestSellerConstants.BestSellerPeriodDays} يوماً).";
        }
        else
        {
            TempData["Error"] = string.IsNullOrWhiteSpace(result.ErrorMessage)
                ? "تعذر تحديث بيانات الأكثر مبيعاً حالياً. يرجى المحاولة لاحقاً."
                : $"فشل تحديث الأكثر مبيعاً: {result.ErrorMessage}";
        }

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin,Developer")]
    public async Task<IActionResult> trash(int page = 1, int pageSize = 10)
    {
        if (!IsEnabled(CapabilityFeatureCodes.ProductView))
            return Forbid();

        var archivedQuery = _context.Products
            .AsNoTracking()
            .Where(p => p.Stockquantity == 0 &&
                (p.Imageurl == DeletedProductImagePath || p.Imageurl == DeletedProductImagePathLegacy));

        var pagedProducts = await PagedResult<Product>.CreateAsync(
            archivedQuery.Include(p => p.Category).OrderByDescending(p => p.Createdat).ThenBy(p => p.Name),
            page,
            pageSize);

        var model = new AdminProductTrashViewModel
        {
            Products = pagedProducts,
            Categories = await _context.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(),
            TotalArchivedProducts = pagedProducts.TotalItems
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        if (!IsEnabled(CapabilityFeatureCodes.ProductCreate))
            return Forbid();

        await PopulateCreateOptionsAsync();
        return View(new AdminProductCreateViewModel
        {
            StockUnit = "Piece",
            RetailPrices = []
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> Create(AdminProductCreateViewModel input)
    {
        if (!IsEnabled(CapabilityFeatureCodes.ProductCreate) ||
            HasBrandMutation(input.Brand) && !IsEnabled(CapabilityFeatureCodes.ProductBrands) ||
            HasRetailMutation(input.IsRetailEnabled, input.RetailPrices) && !IsEnabled(CapabilityFeatureCodes.RetailSelling))
        {
            return Forbid();
        }

        ValidateCreateConfiguration(input);
        var productvw = ToProductViewModel(input);
        ValidateRetailPrices(productvw, product: null, modelPrefix: null);

        ValidateImageCount(input.ProductImages, existingCount: 0, nameof(AdminProductCreateViewModel.ProductImages));

        if (ModelState.IsValid &&
            !await _context.Categories.AsNoTracking().AnyAsync(category => category.Id == input.Categoryid!.Value))
        {
            ModelState.AddModelError(nameof(AdminProductCreateViewModel.Categoryid), "التصنيف المحدد غير صالح.");
        }

        if (!ModelState.IsValid)
            return await CreateValidationViewAsync(input);

        NormalizeRetailRows(productvw);
        var preparedImages = await PrepareImagesAsync(input.ProductImages.NewImages, nameof(AdminProductCreateViewModel.ProductImages));
        if (!ModelState.IsValid)
            return await CreateValidationViewAsync(input);

        var imagePlan = BuildImagePlan(input.ProductImages, [], preparedImages.Count, nameof(AdminProductCreateViewModel.ProductImages));
        if (!ModelState.IsValid || imagePlan == null)
            return await CreateValidationViewAsync(input);

        var writtenImages = new List<string>();
        try
        {
            ValidateProductConfiguration(productvw, isCreate: true, existingProduct: null);
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
        }

        if (!ModelState.IsValid)
            return await CreateValidationViewAsync(input);

        try
        {
            var stockQuantity = CalculateInitialStock(productvw);
            if (stockQuantity > 1000000)
            {
                ModelState.AddModelError(nameof(AdminProductCreateViewModel.Stockquantity), "يجب ألا تتجاوز كمية المخزون المحسوبة 1,000,000.");
                return await CreateValidationViewAsync(input);
            }

            var newProduct = new Product
            {
                Name = productvw.Name.Trim(),
                Description = NullIfWhiteSpace(productvw.Description),
                Price = input.YemeniPrice!.Value,
                YemeniPrice = input.YemeniPrice.Value,
                SaudiPrice = input.SaudiPrice!.Value,
                IsActive = input.IsActive,
                Stockquantity = stockQuantity,
                StockUnit = NormalizeStockUnit(productvw.StockUnit),
                VolumeMl = NormalizeStockUnit(productvw.StockUnit) == "Ml" ? productvw.VolumeMl : null,
                IsRetailEnabled = NormalizeStockUnit(productvw.StockUnit) == "Ml" && productvw.IsRetailEnabled,
                Imageurl = string.Empty,
                Categoryid = productvw.Categoryid,
                Brand = NullIfWhiteSpace(productvw.Brand),
                Company = NullIfWhiteSpace(input.Company),
                Createdat = DateTime.Now
            };

            foreach (var price in ActiveRetailRows(productvw))
            {
                newProduct.RetailPrices.Add(new ProductRetailPrice
                {
                    SizeMl = price.SizeMl,
                    Price = price.Price,
                    IsActive = price.IsActive
                });
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(HttpContext.RequestAborted);
            _context.Products.Add(newProduct);
            await _context.SaveChangesAsync(HttpContext.RequestAborted);

            foreach (var prepared in preparedImages)
            {
                await _imageService.SavePreparedProductImageAsync(prepared, HttpContext.RequestAborted);
                writtenImages.Add(prepared.ImageReference);
            }

            foreach (var item in imagePlan)
            {
                var prepared = preparedImages[item.NewImageIndex!.Value];
                newProduct.ProductImages.Add(new ProductImage
                {
                    ImageReference = prepared.ImageReference,
                    DisplayOrder = item.DisplayOrder,
                    IsPrimary = item.IsPrimary
                });
            }

            newProduct.Imageurl = imagePlan.Single(item => item.IsPrimary).Reference(preparedImages);
            await _context.SaveChangesAsync(HttpContext.RequestAborted);
            await transaction.CommitAsync(HttpContext.RequestAborted);
            _catalogService.InvalidateMetadataCache();
            _invalidationService.InvalidateHomeShowcase();
            TempData["Success"] = "تمت إضافة المنتج بنجاح.";
            return RedirectToAction(nameof(Index));
        }
        catch (OverflowException exception)
        {
            _logger.LogWarning(exception, "Rejected product creation because its initial stock calculation overflowed.");
            ModelState.AddModelError(nameof(AdminProductCreateViewModel.Stockquantity), "تتجاوز كمية المخزون المحسوبة النطاق الرقمي المدعوم.");
            return await CreateValidationViewAsync(input);
        }
        catch (DbUpdateException exception) when (IsDuplicateNormalizedName(exception))
        {
            CleanupNewImages(writtenImages);
            _context.ChangeTracker.Clear();
            ModelState.AddModelError(nameof(AdminProductCreateViewModel.Name), "يوجد منتج آخر بالاسم نفسه.");
            return await CreateValidationViewAsync(input);
        }
        catch (Exception exception)
        {
            CleanupNewImages(writtenImages);
            _context.ChangeTracker.Clear();
            _logger.LogError(exception, "Atomic product creation failed.");
            ModelState.AddModelError(string.Empty, "تعذر حفظ المنتج وصوره. لم يتم إنشاء المنتج، ويمكنك المحاولة مرة أخرى.");
            return await CreateValidationViewAsync(input);
        }
    }

    public async Task<IActionResult> Edit(int id)
    {
        if (!IsEnabled(CapabilityFeatureCodes.ProductEdit))
            return Forbid();

        var product = await _context.Products
            .Include(p => p.RetailPrices)
            .Include(p => p.ProductImages)
            .SingleOrDefaultAsync(p => p.Id == id);
        if (product == null) return NotFound();

        var historicallyUsedIds = await GetHistoricallyUsedRetailPriceIdsAsync(id);

        await PopulateEditOptionsAsync();
        return View(BuildEditViewModel(product, historicallyUsedIds: historicallyUsedIds));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> Edit(
        [Bind(Prefix = nameof(AdminProductEditViewModel.Product))] AdminProductEditInputViewModel input)
    {
        if (!IsEnabled(CapabilityFeatureCodes.ProductEdit))
            return Forbid();

        if (!IsEnabled(CapabilityFeatureCodes.ProductBrands) && HasBrandMutation(input.Brand) ||
            !IsEnabled(CapabilityFeatureCodes.RetailSelling) && HasRetailMutation(input.IsRetailEnabled, input.RetailPrices))
        {
            return Forbid();
        }

        var product = await _context.Products
            .Include(p => p.RetailPrices)
            .Include(p => p.ProductImages)
            .SingleOrDefaultAsync(p => p.Id == input.Id);
        if (product == null) return NotFound();

        if (!IsEnabled(CapabilityFeatureCodes.ProductBrands))
            input.Brand = product.Brand;

        if (!IsEnabled(CapabilityFeatureCodes.RetailSelling))
        {
            input.IsRetailEnabled = product.IsRetailEnabled;
            input.RetailPrices = ToProductEditorViewModel(product).RetailPrices;
        }

        var productVW = ToProductViewModel(input);

        try
        {
            ValidateProductConfiguration(productVW, isCreate: false, existingProduct: product);
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
        }

        ValidateRetailPrices(productVW, product, nameof(AdminProductEditViewModel.Product));

        ValidateImageCount(input.ProductImages, product.ProductImages.Count, $"{nameof(AdminProductEditViewModel.Product)}.{nameof(input.ProductImages)}");

        if (ModelState.IsValid &&
            !await _context.Categories.AsNoTracking().AnyAsync(category => category.Id == productVW.Categoryid))
        {
            ModelState.AddModelError($"{nameof(AdminProductEditViewModel.Product)}.{nameof(ProductVW.Categoryid)}", "التصنيف المحدد غير صالح.");
        }

        if (!ModelState.IsValid)
            return await EditValidationViewAsync(input, product);

        var imagePrefix = $"{nameof(AdminProductEditViewModel.Product)}.{nameof(input.ProductImages)}";
        var preparedImages = await PrepareImagesAsync(input.ProductImages.NewImages, imagePrefix);
        var imagePlan = BuildImagePlan(input.ProductImages, product.ProductImages.ToList(), preparedImages.Count, imagePrefix);
        if (!ModelState.IsValid || imagePlan == null)
            return await EditValidationViewAsync(input, product);

        var writtenImages = new List<string>();
        var removedReferences = new List<string>();
        try
        {
            var stockUnit = NormalizeStockUnit(productVW.StockUnit);
            product.Name = productVW.Name.Trim();
            product.Description = NullIfWhiteSpace(productVW.Description);
            product.Price = input.YemeniPrice!.Value;
            product.YemeniPrice = input.YemeniPrice.Value;
            product.SaudiPrice = input.SaudiPrice!.Value;
            product.IsActive = input.IsActive;
            product.Categoryid = productVW.Categoryid;
            product.Brand = NullIfWhiteSpace(productVW.Brand);
            product.Company = NullIfWhiteSpace(input.Company);
            product.StockUnit = stockUnit;
            product.VolumeMl = stockUnit == "Ml" ? productVW.VolumeMl : null;
            product.IsRetailEnabled = stockUnit == "Ml" && productVW.IsRetailEnabled;

            await using var transaction = await _context.Database.BeginTransactionAsync(HttpContext.RequestAborted);
            await _context.Database.ExecuteSqlRawAsync(
                "SET CONSTRAINTS ux_product_images_product_display_order DEFERRED");
            await SyncRetailPricesAsync(product, productVW);

            var currentPrimary = product.ProductImages.Single(image => image.IsPrimary);
            var requestedPrimary = imagePlan.Single(item => item.IsPrimary);
            if (requestedPrimary.ExistingImageId != currentPrimary.Id)
                currentPrimary.IsPrimary = false;

            // Persist core/retail values and, when needed, clear the old primary first.
            // The filtered one-primary index is not deferrable.
            await _context.SaveChangesAsync(HttpContext.RequestAborted);

            var retainedIds = imagePlan.Where(item => item.ExistingImageId.HasValue)
                .Select(item => item.ExistingImageId!.Value).ToHashSet();
            foreach (var removed in product.ProductImages.Where(image => !retainedIds.Contains(image.Id)).ToList())
            {
                removedReferences.Add(removed.ImageReference);
                _context.ProductImages.Remove(removed);
            }
            await _context.SaveChangesAsync(HttpContext.RequestAborted);

            foreach (var prepared in preparedImages)
            {
                await _imageService.SavePreparedProductImageAsync(prepared, HttpContext.RequestAborted);
                writtenImages.Add(prepared.ImageReference);
            }

            var occupiedOrders = product.ProductImages
                .Where(image => retainedIds.Contains(image.Id))
                .Select(image => image.DisplayOrder)
                .ToHashSet();
            var availableOrders = new Queue<short>(Enumerable.Range(1, 3).Select(value => (short)value)
                .Where(value => !occupiedOrders.Contains(value)));
            var newImagesByIndex = new Dictionary<int, ProductImage>();
            foreach (var item in imagePlan.Where(candidate => candidate.NewImageIndex.HasValue))
            {
                var newIndex = item.NewImageIndex!.Value;
                var image = new ProductImage
                {
                    Product = product,
                    ImageReference = preparedImages[newIndex].ImageReference,
                    DisplayOrder = availableOrders.Dequeue(),
                    IsPrimary = false
                };
                newImagesByIndex.Add(newIndex, image);
                _context.ProductImages.Add(image);
            }
            await _context.SaveChangesAsync(HttpContext.RequestAborted);

            long ResolveImageId(ProductImagePlanItem item) => item.ExistingImageId ?? newImagesByIndex[item.NewImageIndex!.Value].Id;
            await using var reorderCommand = ((NpgsqlConnection)_context.Database.GetDbConnection()).CreateCommand();
            reorderCommand.Transaction = (NpgsqlTransaction)transaction.GetDbTransaction();
            var orderCases = new List<string>();
            for (var index = 0; index < imagePlan.Count; index++)
            {
                orderCases.Add($"WHEN @image_id_{index} THEN @display_order_{index}");
                reorderCommand.Parameters.AddWithValue($"image_id_{index}", ResolveImageId(imagePlan[index]));
                reorderCommand.Parameters.AddWithValue($"display_order_{index}", imagePlan[index].DisplayOrder);
            }
            reorderCommand.Parameters.AddWithValue("product_id", product.Id);
            reorderCommand.CommandText =
                $"UPDATE product_images SET display_order = CASE id {string.Join(' ', orderCases)} ELSE display_order END WHERE product_id = @product_id";
            await reorderCommand.ExecuteNonQueryAsync(HttpContext.RequestAborted);

            var requestedPrimaryId = ResolveImageId(requestedPrimary);
            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE product_images SET is_primary = (id = {requestedPrimaryId}) WHERE product_id = {product.Id}");

            product.Imageurl = requestedPrimary.Reference(preparedImages, product.ProductImages);
            await _context.SaveChangesAsync(HttpContext.RequestAborted);
            await transaction.CommitAsync(HttpContext.RequestAborted);

            CleanupNewImages(removedReferences);

            _catalogService.InvalidateMetadataCache();
            _invalidationService.InvalidateHomeShowcase();
            TempData["Success"] = "تم حفظ تعديلات المنتج بنجاح.";
            return RedirectToAction(nameof(Edit), new { id = product.Id });
        }
        catch (OverflowException exception)
        {
            CleanupNewImages(writtenImages);
            _logger.LogWarning(exception, "Rejected update for product {ProductId} because a numeric value overflowed.", input.Id);
            ModelState.AddModelError(string.Empty, "تتجاوز إحدى القيم الرقمية للمنتج النطاق المدعوم.");
            return await ReloadEditValidationViewAsync(input.Id, input);
        }
        catch (DbUpdateException exception) when (IsDuplicateNormalizedName(exception))
        {
            CleanupNewImages(writtenImages);
            _context.ChangeTracker.Clear();
            ModelState.AddModelError($"{nameof(AdminProductEditViewModel.Product)}.{nameof(input.Name)}", "يوجد منتج آخر بالاسم نفسه.");
            return await ReloadEditValidationViewAsync(input.Id, input);
        }
        catch (Exception exception)
        {
            CleanupNewImages(writtenImages);
            _context.ChangeTracker.Clear();
            _logger.LogError(exception, "Atomic product update failed for {ProductId}.", input.Id);
            ModelState.AddModelError(string.Empty, "تعذر حفظ المنتج وصوره. لم تُحفظ التغييرات، ويمكنك المحاولة مرة أخرى.");
            return await ReloadEditValidationViewAsync(input.Id, input);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdjustStock(
        [Bind(Prefix = nameof(AdminProductEditViewModel.StockAdjustment))] StockAdjustmentViewModel input)
    {
        if (!IsEnabled(CapabilityFeatureCodes.InventoryManagement))
            return Forbid();

        if (!ModelState.IsValid)
            return await StockValidationViewAsync(input);

        var request = new StockAdjustmentRequest(
            input.Id,
            input.Operation!.Value,
            input.SizeOption,
            input.CustomSizeMl,
            input.Quantity!.Value);
        var result = await _inventoryService.AdjustStockAsync(request, HttpContext.RequestAborted);
        if (!result.ProductFound)
            return NotFound();

        if (!result.Succeeded)
        {
            var key = string.IsNullOrEmpty(result.Field)
                ? nameof(AdminProductEditViewModel.StockAdjustment)
                : $"{nameof(AdminProductEditViewModel.StockAdjustment)}.{result.Field}";
            ModelState.AddModelError(key, result.Error!);
            return await StockValidationViewAsync(input);
        }

        _invalidationService.InvalidateHomeShowcase();
        _catalogService.InvalidateMetadataCache();
        TempData["Success"] = input.Operation == StockAdjustmentOperation.Subtract
            ? "تم خصم الكمية من المخزون بنجاح."
            : "تمت إضافة الكمية إلى المخزون بنجاح.";
        return RedirectToAction(nameof(Edit), new { id = input.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, string? returnUrl)
    {
        if (!IsEnabled(CapabilityFeatureCodes.ProductDelete))
            return Forbid();

        var result = await _productDeletionService.DeleteAsync(
            id,
            GetActorUserId(),
            HttpContext.RequestAborted);
        if (result.Code == ProductDeletionResultCode.ProductNotFound)
        {
            TempData["Error"] = "لم يعد المنتج موجوداً. تم تحديث القائمة.";
            return RedirectToProductList(returnUrl);
        }

        if (result.Code == ProductDeletionResultCode.Success)
        {
            _catalogService.InvalidateMetadataCache();
            _invalidationService.InvalidateHomeShowcase();
            TempData["Success"] = "تم حذف المنتج بأمان، ويمكن استعادته خلال 24 ساعة.";
            TempData["ProductUndoSnapshotId"] = result.SnapshotId?.ToString("D");
        }
        else
        {
            TempData["Error"] = result.Code switch
            {
                ProductDeletionResultCode.BlockedByOrders => "لا يمكن حذف المنتج لارتباطه بطلبات سابقة.",
                ProductDeletionResultCode.BlockedBySales => "لا يمكن حذف المنتج لارتباطه بمبيعات سابقة.",
                ProductDeletionResultCode.AlreadyDeleted => "المنتج محذوف بالفعل.",
                ProductDeletionResultCode.StorageFailure => "تعذر حفظ صور المنتج للاستعادة. لم يتم حذف المنتج.",
                ProductDeletionResultCode.SnapshotFailure => "تعذر إنشاء نسخة الاستعادة. لم يتم حذف المنتج.",
                ProductDeletionResultCode.ConcurrencyFailure => "تغيّرت مراجع المنتج أثناء الحذف. لم يتم حذف المنتج.",
                _ => "تعذر حذف المنتج بأمان. لم يتم إجراء أي تغيير."
            };
        }

        return RedirectToProductList(returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Undo(Guid snapshotId, string? returnUrl)
    {
        if (!IsEnabled(CapabilityFeatureCodes.ProductDelete))
            return Forbid();

        var result = await _productDeletionService.UndoAsync(
            snapshotId,
            GetActorUserId(),
            HttpContext.RequestAborted);
        if (result.Code == ProductUndoResultCode.SnapshotNotFound)
        {
            TempData["Error"] = "لم تعد عملية الاستعادة متاحة.";
            return RedirectToProductList(returnUrl);
        }

        if (result.Code == ProductUndoResultCode.Success)
        {
            _catalogService.InvalidateMetadataCache();
            _invalidationService.InvalidateHomeShowcase();
            TempData["Success"] = "تمت استعادة المنتج بنجاح.";
        }
        else
        {
            TempData["Error"] = result.Code switch
            {
                ProductUndoResultCode.AlreadyRestored => "تمت استعادة المنتج مسبقاً.",
                ProductUndoResultCode.Expired => "انتهت مهلة استعادة المنتج.",
                ProductUndoResultCode.ProductIdConflict => "تعذر الاستعادة لأن معرّف المنتج مستخدم حالياً.",
                ProductUndoResultCode.CategoryMissing => "تعذر الاستعادة لأن التصنيف الأصلي غير موجود.",
                ProductUndoResultCode.RestorationFailed => "تعذر استعادة بيانات المنتج أو صوره كاملة.",
                ProductUndoResultCode.ConcurrencyFailure => "حدث تعارض أثناء الاستعادة. لم يتم إنشاء منتج جزئي.",
                _ => "تعذر استعادة المنتج بأمان."
            };
        }

        return RedirectToProductList(returnUrl);
    }

    private static ProductVW ToProductViewModel(Product product, List<int>? historicallyUsedIds = null) => new()
    {
        Id = product.Id,
        Name = product.Name,
        Description = product.Description,
        Price = product.Price,
        Stockquantity = product.Stockquantity,
        StockUnit = product.StockUnit,
        VolumeMl = product.VolumeMl,
        IsRetailEnabled = product.IsRetailEnabled,
        Existingimage = product.Imageurl,
        Categoryid = product.Categoryid,
        Brand = product.Brand,
        RetailPrices = product.RetailPrices
            .OrderBy(price => price.SizeMl)
            .Select(price => new ProductRetailPriceInput
            {
                Id = price.Id,
                SizeMl = price.SizeMl,
                Price = price.Price,
                IsActive = price.IsActive,
                IsHistoricallyUsed = historicallyUsedIds != null && historicallyUsedIds.Contains(price.Id)
            })
            .ToList()
    };

    private static AdminProductEditInputViewModel ToProductEditorViewModel(Product product) => new()
    {
        Id = product.Id,
        Name = product.Name,
        Company = product.Company,
        Description = product.Description,
        YemeniPrice = product.YemeniPrice,
        SaudiPrice = product.SaudiPrice,
        IsActive = product.IsActive,
        Stockquantity = product.Stockquantity,
        StockUnit = product.StockUnit,
        VolumeMl = product.VolumeMl,
        IsRetailEnabled = product.IsRetailEnabled,
        Categoryid = product.Categoryid,
        Brand = product.Brand,
        RetailPrices = product.RetailPrices.OrderBy(price => price.SizeMl).Select(price => new AdminProductCreateRetailPriceInput
        {
            Id = price.Id,
            SizeMl = price.SizeMl,
            Price = price.Price,
            IsActive = price.IsActive
        }).ToList(),
        ProductImages = new AdminProductImagesInputViewModel
        {
            ExistingImages = product.ProductImages.OrderBy(image => image.DisplayOrder)
                .Select(image => new AdminProductExistingImageViewModel(
                    image.Id, image.ImageReference, image.DisplayOrder, image.IsPrimary)).ToList()
        }
    };

    private static AdminProductEditViewModel BuildEditViewModel(
        Product product,
        AdminProductEditInputViewModel? submittedProduct = null,
        StockAdjustmentViewModel? submittedAdjustment = null,
        List<int>? historicallyUsedIds = null)
    {
        var isMlProduct = string.Equals(product.StockUnit, "Ml", StringComparison.OrdinalIgnoreCase);
        var baseSizeMl = product.VolumeMl.GetValueOrDefault();
        var sizes = new List<StockAdjustmentSizeViewModel>();
        if (isMlProduct && baseSizeMl > 0)
        {
            sizes.Add(new(
                StockAdjustmentSizeOptions.Base,
                baseSizeMl,
                $"{baseSizeMl} مل — الحجم الأساسي"));

            if (product.IsRetailEnabled)
            {
                sizes.AddRange(product.RetailPrices
                    .Where(price => price.IsActive && price.SizeMl > 0 && price.SizeMl < baseSizeMl)
                    .OrderBy(price => price.SizeMl)
                    .Select(price => new StockAdjustmentSizeViewModel(
                        $"{StockAdjustmentSizeOptions.RetailPrefix}{price.Id}",
                        price.SizeMl,
                        $"{price.SizeMl} مل — تجزئة")));
            }
        }

        return new AdminProductEditViewModel
        {
            Product = submittedProduct ?? ToProductEditorViewModel(product),
            StockAdjustment = submittedAdjustment ?? new StockAdjustmentViewModel
            {
                Id = product.Id,
                Operation = StockAdjustmentOperation.Add,
                SizeOption = StockAdjustmentSizeOptions.Base,
                Quantity = 1
            },
            StockSizes = sizes
        };
    }

    private async Task PopulateEditOptionsAsync()
    {
        ViewBag.Categories = await _productService.GetCategoriesAsync();
        ViewBag.Brands = IsEnabled(CapabilityFeatureCodes.ProductBrands) ? await _context.Products
            .AsNoTracking()
            .Where(product => !string.IsNullOrWhiteSpace(product.Brand))
            .Select(product => product.Brand!.Trim())
            .Distinct()
            .ToListAsync() : [];
    }

    private IActionResult RedirectToProductList(string? returnUrl) =>
        !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? Redirect(returnUrl)
            : RedirectToAction(nameof(Index));

    private static ProductVW ToProductViewModel(AdminProductEditorViewModel input) => new()
    {
        Categoryid = input.Categoryid.GetValueOrDefault(),
        Name = input.Name ?? string.Empty,
        Description = input.Description,
        Price = input.YemeniPrice.GetValueOrDefault(),
        Stockquantity = input.Stockquantity.GetValueOrDefault(),
        StockUnit = input.StockUnit ?? string.Empty,
        VolumeMl = input.VolumeMl,
        IsRetailEnabled = input.IsRetailEnabled,
        Brand = input.Brand,
        RetailPrices = input.RetailPrices.Select(price => new ProductRetailPriceInput
        {
            Id = price.Id,
            SizeMl = price.SizeMl.GetValueOrDefault(),
            Price = price.Price.GetValueOrDefault(),
            IsActive = price.IsActive
        }).ToList()
    };

    private async Task PopulateCreateOptionsAsync()
    {
        ViewBag.Categoryid = new SelectList(
            await _context.Categories.AsNoTracking().OrderBy(category => category.Name).ToListAsync(),
            "Id",
            "Name");
        ViewBag.Brands = IsEnabled(CapabilityFeatureCodes.ProductBrands) ? await _context.Products
            .AsNoTracking()
            .Where(product => !string.IsNullOrWhiteSpace(product.Brand))
            .Select(product => product.Brand!.Trim())
            .Distinct()
            .OrderBy(brand => brand)
            .ToListAsync() : [];
    }

    private async Task<IActionResult> CreateValidationViewAsync(AdminProductCreateViewModel submitted)
    {
        if (submitted.ProductImages.NewImages.Count > 0)
        {
            AddModelErrorIfAbsent(
                $"{nameof(AdminProductCreateViewModel.ProductImages)}.{nameof(AdminProductImagesInputViewModel.NewImages)}",
                "أعد اختيار صور المنتج قبل الحفظ لأسباب أمنية في المتصفح.");
            submitted.ProductImages.NewImages = [];
            submitted.ProductImages.ImageOrder = null;
            submitted.ProductImages.PrimaryImageKey = null;
            ModelState.Remove($"{nameof(AdminProductCreateViewModel.ProductImages)}.{nameof(AdminProductImagesInputViewModel.ImageOrder)}");
            ModelState.Remove($"{nameof(AdminProductCreateViewModel.ProductImages)}.{nameof(AdminProductImagesInputViewModel.PrimaryImageKey)}");
        }
        await PopulateCreateOptionsAsync();
        return View("Create", submitted);
    }

    private void ValidateCreateConfiguration(AdminProductCreateViewModel input)
    {
        if (!string.Equals(input.StockUnit, "Ml", StringComparison.OrdinalIgnoreCase))
        {
            if (input.IsRetailEnabled)
                AddModelErrorIfAbsent(nameof(AdminProductCreateViewModel.IsRetailEnabled), "لا يمكن تفعيل التجزئة إلا للمنتجات التي وحدتها مل.");

            return;
        }

        if (!input.VolumeMl.HasValue)
            AddModelErrorIfAbsent(nameof(AdminProductCreateViewModel.VolumeMl), "حجم العبوة مطلوب للمنتجات التي تُدار بالمل.");
    }

    private void AddModelErrorIfAbsent(string key, string message)
    {
        if (!ModelState.TryGetValue(key, out var entry) || entry.Errors.Count == 0)
            ModelState.AddModelError(key, message);
    }

    private async Task<IActionResult> EditValidationViewAsync(AdminProductEditInputViewModel submitted, Product product)
    {
        submitted.Stockquantity = product.Stockquantity;
        var postedKeys = (submitted.ProductImages.ImageOrder ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var postedExistingIds = postedKeys
            .Where(key => key.StartsWith("existing:", StringComparison.Ordinal) && long.TryParse(key[9..], out _))
            .Select(key => long.Parse(key[9..]))
            .ToList();
        var selectedImages = postedExistingIds.Count > 0
            ? postedExistingIds.Select(id => product.ProductImages.FirstOrDefault(image => image.Id == id)).OfType<ProductImage>().ToList()
            : product.ProductImages.OrderBy(image => image.DisplayOrder).ToList();
        var primaryId = submitted.ProductImages.PrimaryImageKey?.StartsWith("existing:", StringComparison.Ordinal) == true &&
                        long.TryParse(submitted.ProductImages.PrimaryImageKey[9..], out var parsedPrimaryId)
            ? parsedPrimaryId
            : selectedImages.FirstOrDefault(image => image.IsPrimary)?.Id ?? selectedImages.FirstOrDefault()?.Id;
        submitted.ProductImages.ExistingImages = selectedImages.Select((image, index) =>
            new AdminProductExistingImageViewModel(image.Id, image.ImageReference, (short)(index + 1), image.Id == primaryId)).ToList();
        if (submitted.ProductImages.NewImages.Count > 0)
        {
            AddModelErrorIfAbsent(
                $"{nameof(AdminProductEditViewModel.Product)}.{nameof(submitted.ProductImages)}.{nameof(AdminProductImagesInputViewModel.NewImages)}",
                "أعد اختيار الصور الجديدة قبل الحفظ لأسباب أمنية في المتصفح.");
            submitted.ProductImages.NewImages = [];
        }
        submitted.ProductImages.ImageOrder = string.Join(',', submitted.ProductImages.ExistingImages.Select(image => $"existing:{image.Id}"));
        submitted.ProductImages.PrimaryImageKey = primaryId.HasValue ? $"existing:{primaryId.Value}" : null;
        submitted.ProductImages.RetainedImageIds = selectedImages.Select(image => image.Id).ToList();
        submitted.ProductImages.RemovedImageIds = [];
        ModelState.Remove($"{nameof(AdminProductEditViewModel.Product)}.{nameof(submitted.ProductImages)}.{nameof(AdminProductImagesInputViewModel.ImageOrder)}");
        ModelState.Remove($"{nameof(AdminProductEditViewModel.Product)}.{nameof(submitted.ProductImages)}.{nameof(AdminProductImagesInputViewModel.PrimaryImageKey)}");
        await PopulateEditOptionsAsync();
        return View("Edit", BuildEditViewModel(product, submittedProduct: submitted));
    }

    private async Task<IActionResult> ReloadEditValidationViewAsync(int productId, AdminProductEditInputViewModel submitted)
    {
        var product = await _context.Products.AsNoTracking()
            .Include(candidate => candidate.RetailPrices)
            .Include(candidate => candidate.ProductImages)
            .SingleOrDefaultAsync(candidate => candidate.Id == productId);
        return product == null ? NotFound() : await EditValidationViewAsync(submitted, product);
    }

    private async Task<IActionResult> StockValidationViewAsync(StockAdjustmentViewModel submitted)
    {
        var product = await _context.Products
            .AsNoTracking()
            .Include(candidate => candidate.RetailPrices)
            .Include(candidate => candidate.ProductImages)
            .SingleOrDefaultAsync(candidate => candidate.Id == submitted.Id);
        if (product == null)
            return NotFound();

        var historicallyUsedIds = await GetHistoricallyUsedRetailPriceIdsAsync(product.Id);
        await PopulateEditOptionsAsync();
        return View("Edit", BuildEditViewModel(
            product,
            submittedAdjustment: submitted,
            historicallyUsedIds: historicallyUsedIds));
    }

    private void ValidateRetailPrices(ProductVW model, Product? product, string? modelPrefix)
    {
        model.RetailPrices ??= new List<ProductRetailPriceInput>();
        if (!string.Equals(model.StockUnit, "Ml", StringComparison.OrdinalIgnoreCase) || !model.IsRetailEnabled)
            return;

        var knownIds = product?.RetailPrices.Select(price => price.Id).ToHashSet() ?? [];
        var submittedIds = new HashSet<int>();
        var sizeIndexes = new Dictionary<int, int>();
        var fieldPrefix = string.IsNullOrEmpty(modelPrefix) ? string.Empty : $"{modelPrefix}.";
        for (var index = 0; index < model.RetailPrices.Count; index++)
        {
            var row = model.RetailPrices[index];
            var prefix = $"{fieldPrefix}{nameof(ProductVW.RetailPrices)}[{index}]";

            if (product != null && row.Id.HasValue && !knownIds.Contains(row.Id.Value))
                AddModelErrorIfAbsent(prefix, "سعر التجزئة المحدد لا ينتمي إلى هذا المنتج.");
            else if (product != null && row.Id.HasValue && !submittedIds.Add(row.Id.Value))
                AddModelErrorIfAbsent(prefix, "لا يمكن إرسال سعر التجزئة نفسه أكثر من مرة.");

            if (row.SizeMl <= 0)
                AddModelErrorIfAbsent($"{prefix}.{nameof(ProductRetailPriceInput.SizeMl)}", "حجم التجزئة مطلوب ويجب أن يكون أكبر من صفر.");
            else if (model.VolumeMl is > 0 && row.SizeMl >= model.VolumeMl.Value)
                AddModelErrorIfAbsent($"{prefix}.{nameof(ProductRetailPriceInput.SizeMl)}", "يجب أن يكون حجم التجزئة أصغر من حجم العبوة الأساسي.");
            else if (product != null && row.Id.HasValue && product.RetailPrices.Any(price =>
                         price.Id != row.Id.Value && price.SizeMl == row.SizeMl))
                AddModelErrorIfAbsent($"{prefix}.{nameof(ProductRetailPriceInput.SizeMl)}", "هذا الحجم موجود مسبقاً لهذا المنتج، حتى لو كان غير نشط.");

            if (row.Price <= 0)
                AddModelErrorIfAbsent($"{prefix}.{nameof(ProductRetailPriceInput.Price)}", "سعر التجزئة مطلوب ويجب أن يكون أكبر من صفر.");

            if (row.SizeMl <= 0)
                continue;

            if (sizeIndexes.TryGetValue(row.SizeMl, out var firstIndex))
            {
                AddModelErrorIfAbsent($"{prefix}.{nameof(ProductRetailPriceInput.SizeMl)}", "لا يمكن تكرار حجم التجزئة للمنتج نفسه.");
                AddModelErrorIfAbsent(
                    $"{fieldPrefix}{nameof(ProductVW.RetailPrices)}[{firstIndex}].{nameof(ProductRetailPriceInput.SizeMl)}",
                    "لا يمكن تكرار حجم التجزئة للمنتج نفسه.");
            }
            else
            {
                sizeIndexes[row.SizeMl] = index;
            }
        }

        var hasValidActiveRow = model.RetailPrices.Any(row =>
            row.IsActive &&
            row.SizeMl is > 0 and <= 1000000 &&
            row.Price is >= 0.01m and <= 1000000m &&
            model.VolumeMl is > 0 &&
            row.SizeMl < model.VolumeMl.Value &&
            model.RetailPrices.Count(candidate => candidate.SizeMl == row.SizeMl) == 1 &&
            (product == null || !row.Id.HasValue || knownIds.Contains(row.Id.Value)) &&
            (product == null || !row.Id.HasValue || product.RetailPrices.All(price =>
                price.Id == row.Id.Value || price.SizeMl != row.SizeMl)));

        if (!hasValidActiveRow)
        {
            AddModelErrorIfAbsent(
                $"{fieldPrefix}{nameof(ProductVW.RetailPrices)}",
                "يجب إضافة سعر تجزئة واحد على الأقل عند تفعيل البيع بالتجزئة.");
        }
    }

    private static void ValidateProductConfiguration(ProductVW model, bool isCreate, Product? existingProduct)
    {
        model.StockUnit = NormalizeStockUnit(model.StockUnit);

        if (model.StockUnit != "Ml" && model.IsRetailEnabled)
            throw new InvalidOperationException("لا يمكن تفعيل التجزئة إلا للمنتجات التي وحدتها مل.");

        if (model.StockUnit == "Ml")
        {
            if (model.VolumeMl is not > 0)
                throw new InvalidOperationException("حجم العبوة الأساسي مطلوب للمنتجات التي تُدار بالمل.");

            if (!isCreate &&
                existingProduct != null &&
                existingProduct.Stockquantity > 0 &&
                !string.Equals(existingProduct.StockUnit, model.StockUnit, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("لا يمكن تغيير وحدة المخزون لمنتج لديه رصيد قائم. أنشئ منتجاً جديداً أو استخدم تسوية مخزون واضحة.");
            }

        }
        else
        {
            if (!isCreate &&
                existingProduct != null &&
                existingProduct.Stockquantity > 0 &&
                !string.Equals(existingProduct.StockUnit, model.StockUnit, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("لا يمكن تغيير وحدة المخزون لمنتج لديه رصيد قائم. أنشئ منتجاً جديداً أو استخدم تسوية مخزون واضحة.");
            }

            model.VolumeMl = null;
            model.IsRetailEnabled = false;
        }
    }

    private static int CalculateInitialStock(ProductVW model)
    {
        if (NormalizeStockUnit(model.StockUnit) == "Ml")
            return checked(model.Stockquantity * (model.VolumeMl ?? 0));

        return model.Stockquantity;
    }

    private static void NormalizeRetailRows(ProductVW model)
    {
        model.RetailPrices = model.RetailPrices
            .Where(price => price.SizeMl > 0 || price.Price > 0 || price.Id.HasValue)
            .ToList();
    }

    private static IEnumerable<ProductRetailPriceInput> ActiveRetailRows(ProductVW model)
    {
        if (NormalizeStockUnit(model.StockUnit) != "Ml" || !model.IsRetailEnabled)
            return [];

        return model.RetailPrices
            .Where(price => price.SizeMl > 0 && price.Price > 0)
            .ToList();
    }

    private async Task SyncRetailPricesAsync(Product product, ProductVW model)
    {
        var isRetailEnabled = product.StockUnit == "Ml" && model.IsRetailEnabled;
        if (!isRetailEnabled)
        {
            foreach (var input in model.RetailPrices)
            {
                if (!input.Id.HasValue)
                    continue;

                var inputId = input.Id.Value;
                var existing = product.RetailPrices.FirstOrDefault(price => price.Id == inputId);
                if (existing != null)
                {
                    existing.SizeMl = input.SizeMl;
                    existing.Price = input.Price;
                    existing.IsActive = input.IsActive;
                }
            }

            return;
        }

        var submittedRows = ActiveRetailRows(model).ToList();
        var seenIds = submittedRows.Where(input => input.Id.HasValue).Select(input => input.Id!.Value).ToHashSet();

        var toRemove = product.RetailPrices.Where(p => !seenIds.Contains(p.Id)).ToList();

        if (toRemove.Any())
        {
            var removeIds = toRemove.Select(r => r.Id).ToList();
            var historicallyUsedIds = await _context.ProductRetailPrices
                .Where(p => removeIds.Contains(p.Id))
                .Where(p => p.Orderitems.Any() || p.SaleItems.Any())
                .Select(p => p.Id)
                .ToListAsync();

            foreach (var r in toRemove)
            {
                if (historicallyUsedIds.Contains(r.Id))
                {
                    r.IsActive = false;
                }
                else
                {
                    _context.ProductRetailPrices.Remove(r);
                }
            }
        }

        foreach (var input in submittedRows)
        {
            var existing = input.Id.HasValue
                ? product.RetailPrices.FirstOrDefault(price => price.Id == input.Id.Value)
                : product.RetailPrices.FirstOrDefault(price => price.SizeMl == input.SizeMl);

            if (existing == null)
            {
                product.RetailPrices.Add(new ProductRetailPrice
                {
                    SizeMl = input.SizeMl,
                    Price = input.Price,
                    IsActive = input.IsActive
                });
            }
            else
            {
                existing.SizeMl = input.SizeMl;
                existing.Price = input.Price;
                existing.IsActive = input.IsActive;
            }
        }
    }

    private Task<List<int>> GetHistoricallyUsedRetailPriceIdsAsync(int productId) =>
        _context.ProductRetailPrices
            .Where(price => price.ProductId == productId)
            .Where(price => price.Orderitems.Any() || price.SaleItems.Any())
            .Select(price => price.Id)
            .ToListAsync();

    private static string NormalizeStockUnit(string? stockUnit) =>
        string.Equals(stockUnit, "Ml", StringComparison.OrdinalIgnoreCase) ? "Ml" : "Piece";

    private bool IsEnabled(string featureCode) => _capabilityEvaluator.IsFeatureEnabled(featureCode);

    private int? GetActorUserId() =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ? userId : null;

    private static bool HasBrandMutation(string? brand) => !string.IsNullOrWhiteSpace(brand);

    private static bool HasRetailMutation(bool isRetailEnabled, IEnumerable<ProductRetailPriceInput>? prices) =>
        isRetailEnabled || prices?.Any(price => price.Id.HasValue || price.SizeMl > 0 || price.Price > 0) == true;

    private static bool HasRetailMutation(bool isRetailEnabled, IEnumerable<AdminProductCreateRetailPriceInput>? prices) =>
        isRetailEnabled || prices?.Any(price => price.Id.HasValue || price.SizeMl > 0 || price.Price > 0) == true;

    private void ValidateImageCount(AdminProductImagesInputViewModel images, int existingCount, string prefix)
    {
        images.NewImages ??= [];
        images.RetainedImageIds ??= [];
        images.RemovedImageIds ??= [];
        var explicitExistingState = images.RetainedImageIds.Count > 0 || images.RemovedImageIds.Count > 0 ||
                                    !string.IsNullOrWhiteSpace(images.ImageOrder);
        var retainedCount = explicitExistingState ? images.RetainedImageIds.Distinct().Count() : existingCount;
        var total = retainedCount + images.NewImages.Count;
        if (total < 1)
            AddModelErrorIfAbsent(prefix, "يجب الاحتفاظ بصورة واحدة على الأقل للمنتج.");
        else if (total > 3)
            AddModelErrorIfAbsent(prefix, "يمكن إضافة ثلاث صور كحد أقصى للمنتج.");
    }

    private async Task<List<PreparedProductImage>> PrepareImagesAsync(List<IFormFile> files, string prefix)
    {
        var prepared = new List<PreparedProductImage>();
        for (var index = 0; index < files.Count; index++)
        {
            var result = await _imageService.PrepareProductImageAsync(files[index], HttpContext.RequestAborted);
            if (result.Image == null)
                AddModelErrorIfAbsent($"{prefix}.{nameof(AdminProductImagesInputViewModel.NewImages)}", result.Error!);
            else
                prepared.Add(result.Image);
        }

        return prepared;
    }

    private List<ProductImagePlanItem>? BuildImagePlan(
        AdminProductImagesInputViewModel input,
        IReadOnlyList<ProductImage> existing,
        int newImageCount,
        string prefix)
    {
        var existingById = existing.ToDictionary(image => image.Id);
        var explicitState = input.RetainedImageIds.Count > 0 || input.RemovedImageIds.Count > 0 ||
                            !string.IsNullOrWhiteSpace(input.ImageOrder);
        var retainedIds = explicitState
            ? input.RetainedImageIds.Distinct().ToList()
            : existing.OrderBy(image => image.DisplayOrder).Select(image => image.Id).ToList();

        if (retainedIds.Any(id => !existingById.ContainsKey(id)) ||
            input.RemovedImageIds.Any(id => !existingById.ContainsKey(id)) ||
            retainedIds.Intersect(input.RemovedImageIds).Any())
        {
            AddModelErrorIfAbsent(prefix, "تعذر التحقق من الصور الحالية. حدّث الصفحة وحاول مرة أخرى.");
            return null;
        }

        var expectedKeys = retainedIds.Select(id => $"existing:{id}")
            .Concat(Enumerable.Range(0, newImageCount).Select(index => $"new:{index}"))
            .ToHashSet(StringComparer.Ordinal);
        var orderedKeys = string.IsNullOrWhiteSpace(input.ImageOrder)
            ? existing.OrderBy(image => image.DisplayOrder).Where(image => retainedIds.Contains(image.Id))
                .Select(image => $"existing:{image.Id}")
                .Concat(Enumerable.Range(0, newImageCount).Select(index => $"new:{index}"))
                .ToList()
            : input.ImageOrder.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

        if (orderedKeys.Count != expectedKeys.Count || orderedKeys.Distinct(StringComparer.Ordinal).Count() != orderedKeys.Count ||
            orderedKeys.Any(key => !expectedKeys.Contains(key)))
        {
            AddModelErrorIfAbsent(prefix, "ترتيب الصور المرسل غير صالح.");
            return null;
        }

        if (orderedKeys.Count is < 1 or > 3)
        {
            AddModelErrorIfAbsent(prefix, "يجب أن يحتوي المنتج على صورة واحدة إلى ثلاث صور.");
            return null;
        }

        var primaryKey = input.PrimaryImageKey;
        if (string.IsNullOrWhiteSpace(primaryKey) || !expectedKeys.Contains(primaryKey))
        {
            primaryKey = existing.FirstOrDefault(image => image.IsPrimary && retainedIds.Contains(image.Id)) is { } primary
                ? $"existing:{primary.Id}"
                : orderedKeys[0];
        }

        var plan = new List<ProductImagePlanItem>();
        for (var order = 0; order < orderedKeys.Count; order++)
        {
            var key = orderedKeys[order];
            if (key.StartsWith("existing:", StringComparison.Ordinal) && long.TryParse(key[9..], out var existingId))
                plan.Add(new ProductImagePlanItem(existingId, null, (short)(order + 1), key == primaryKey));
            else if (key.StartsWith("new:", StringComparison.Ordinal) && int.TryParse(key[4..], out var newIndex) && newIndex >= 0 && newIndex < newImageCount)
                plan.Add(new ProductImagePlanItem(null, newIndex, (short)(order + 1), key == primaryKey));
            else
            {
                AddModelErrorIfAbsent(prefix, "بيانات إحدى الصور غير صالحة.");
                return null;
            }
        }

        return plan.Count(item => item.IsPrimary) == 1 ? plan : null;
    }

    private void CleanupNewImages(IEnumerable<string> references)
    {
        foreach (var reference in references)
        {
            try
            {
                _imageService.DeleteImage("products", reference);
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "Could not clean up product image {ImageReference}.", reference);
            }
        }
    }

    private static bool IsDuplicateNormalizedName(DbUpdateException exception) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "ux_products_normalized_name"
        };

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private sealed record ProductImagePlanItem(
        long? ExistingImageId,
        int? NewImageIndex,
        short DisplayOrder,
        bool IsPrimary)
    {
        public string Reference(
            IReadOnlyList<PreparedProductImage> prepared,
            IEnumerable<ProductImage>? existing = null) =>
            ExistingImageId.HasValue
                ? existing!.Single(image => image.Id == ExistingImageId.Value).ImageReference
                : prepared[NewImageIndex!.Value].ImageReference;
    }

    private async Task<(int Active, int Archived, int LowStock, int OutOfStock)> GetInventorySummaryAsync()
    {
        var summary = await _context.Products
            .AsNoTracking()
            .GroupBy(_ => 1)
            .Select(group => new
            {
                Active = group.Count(p => !(p.Stockquantity == 0 &&
                    (p.Imageurl == DeletedProductImagePath || p.Imageurl == DeletedProductImagePathLegacy))),
                Archived = group.Count(p => p.Stockquantity == 0 &&
                    (p.Imageurl == DeletedProductImagePath || p.Imageurl == DeletedProductImagePathLegacy)),
                LowStock = group.Count(p =>
                    !(p.Stockquantity == 0 &&
                      (p.Imageurl == DeletedProductImagePath || p.Imageurl == DeletedProductImagePathLegacy)) &&
                    p.Stockquantity > 0 &&
                    ((p.StockUnit == "Ml" && p.VolumeMl != null && p.Stockquantity < p.VolumeMl * 5) ||
                     (p.StockUnit != "Ml" && p.Stockquantity < 5))),
                OutOfStock = group.Count(p =>
                    !(p.Stockquantity == 0 &&
                      (p.Imageurl == DeletedProductImagePath || p.Imageurl == DeletedProductImagePathLegacy)) &&
                    p.Stockquantity <= 0)
            })
            .SingleOrDefaultAsync();

        return summary == null
            ? (0, 0, 0, 0)
            : (summary.Active, summary.Archived, summary.LowStock, summary.OutOfStock);
    }

}
