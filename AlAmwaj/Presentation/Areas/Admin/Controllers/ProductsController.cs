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
namespace AlAmwaj.Presentation.Areas.Admin.Controllers;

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

    public async Task<IActionResult> Index(
        string? search,
        int? categoryId,
        string? status,
        int page = 1,
        int pageSize = 10)
    {
        if (!IsEnabled(CapabilityFeatureCodes.ProductView))
            return Forbid();

        var canFilter = IsEnabled(CapabilityFeatureCodes.ProductSearchFilter);
        if (!canFilter)
        {
            search = null;
            categoryId = null;
            status = null;
        }

        search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        categoryId = categoryId > 0 ? categoryId : null;
        status = status?.Trim().ToLowerInvariant();
        if (status is not ("active" or "inactive"))
            status = null;

        var productsQuery = _context.Products.AsNoTracking();
        var statistics = await productsQuery
            .GroupBy(_ => 1)
            .Select(group => new
            {
                Total = group.Count(),
                Active = group.Count(product => product.IsActive),
                Inactive = group.Count(product => !product.IsActive)
            })
            .SingleOrDefaultAsync();

        var filteredQuery = productsQuery;
        if (search != null)
        {
            filteredQuery = filteredQuery.Where(p =>
                p.Name.Contains(search) ||
                (!string.IsNullOrWhiteSpace(p.Description) && p.Description.Contains(search)) ||
                (!string.IsNullOrWhiteSpace(p.Brand) && p.Brand.Contains(search)) ||
                (p.Category != null && p.Category.Name.Contains(search)));
        }

        if (categoryId.HasValue)
            filteredQuery = filteredQuery.Where(product => product.Categoryid == categoryId.Value);

        if (status == "active")
            filteredQuery = filteredQuery.Where(product => product.IsActive);
        else if (status == "inactive")
            filteredQuery = filteredQuery.Where(product => !product.IsActive);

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
            Search = search ?? string.Empty,
            CategoryId = categoryId,
            Status = status ?? string.Empty,
            Categories = canFilter
                ? await _context.Categories
                    .AsNoTracking()
                    .OrderBy(category => category.Name)
                    .Select(category => new AdminProductCategoryOptionViewModel
                    {
                        Id = category.Id,
                        Name = category.Name
                    })
                    .ToListAsync()
                : Array.Empty<AdminProductCategoryOptionViewModel>(),
            TotalProducts = statistics?.Total ?? 0,
            ActiveProducts = statistics?.Active ?? 0,
            InactiveProducts = statistics?.Inactive ?? 0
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
        return View(new AdminProductCreateViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminProductCreateViewModel input)
    {
        if (!IsEnabled(CapabilityFeatureCodes.ProductCreate))
            return Forbid();

        ValidateImageCount(input.ProductImages, existingCount: 0, nameof(AdminProductCreateViewModel.ProductImages));

        if (ModelState.IsValid &&
            !await _context.Categories.AsNoTracking().AnyAsync(category => category.Id == input.Categoryid!.Value))
        {
            ModelState.AddModelError(nameof(AdminProductCreateViewModel.Categoryid), "التصنيف المحدد غير صالح.");
        }

        if (!ModelState.IsValid)
            return await CreateValidationViewAsync(input);

        var preparedImages = await PrepareImagesAsync(input.ProductImages.NewImages, nameof(AdminProductCreateViewModel.ProductImages));
        if (!ModelState.IsValid)
            return await CreateValidationViewAsync(input);

        var imagePlan = BuildImagePlan(input.ProductImages, [], preparedImages.Count, nameof(AdminProductCreateViewModel.ProductImages));
        if (!ModelState.IsValid || imagePlan == null)
            return await CreateValidationViewAsync(input);

        var writtenImages = new List<string>();
        try
        {
            var strategy = _context.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                var newProduct = new Product
                {
                    Name = input.Name!.Trim(),
                    Description = NullIfWhiteSpace(input.Description),
                    Price = input.YemeniPrice!.Value,
                    YemeniPrice = input.YemeniPrice.Value,
                    SaudiPrice = input.SaudiPrice!.Value,
                    IsActive = input.IsActive,
                    Stockquantity = 5,
                    StockUnit = "Piece",
                    VolumeMl = null,
                    IsRetailEnabled = false,
                    Imageurl = null,
                    Categoryid = input.Categoryid!.Value,
                    Brand = null,
                    Company = NullIfWhiteSpace(input.Company),
                    Createdat = DateTime.Now
                };

                await using var transaction = await _context.Database.BeginTransactionAsync(HttpContext.RequestAborted);
                _context.Products.Add(newProduct);
                await _context.SaveChangesAsync(HttpContext.RequestAborted);

                foreach (var prepared in preparedImages)
                {
                    await _imageService.SavePreparedProductImageAsync(prepared, HttpContext.RequestAborted);
                    if (!writtenImages.Contains(prepared.ImageReference))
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

                newProduct.Imageurl = imagePlan.SingleOrDefault(item => item.IsPrimary)?.Reference(preparedImages);
                await _context.SaveChangesAsync(HttpContext.RequestAborted);
                await transaction.CommitAsync(HttpContext.RequestAborted);
            });

            _catalogService.InvalidateMetadataCache();
            _invalidationService.InvalidateHomeShowcase();
            TempData["Success"] = "تمت إضافة المنتج بنجاح.";
            return RedirectToAction(nameof(Index));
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
    public async Task<IActionResult> Edit(
        [Bind(Prefix = nameof(AdminProductEditViewModel.Product))] AdminProductEditInputViewModel input)
    {
        if (!IsEnabled(CapabilityFeatureCodes.ProductEdit))
            return Forbid();

        var product = await _context.Products
            .Include(p => p.RetailPrices)
            .Include(p => p.ProductImages)
            .SingleOrDefaultAsync(p => p.Id == input.Id);
        if (product == null) return NotFound();

        ValidateImageCount(input.ProductImages, product.ProductImages.Count, $"{nameof(AdminProductEditViewModel.Product)}.{nameof(input.ProductImages)}");

        if (ModelState.IsValid &&
            !await _context.Categories.AsNoTracking().AnyAsync(category => category.Id == input.Categoryid!.Value))
        {
            ModelState.AddModelError($"{nameof(AdminProductEditViewModel.Product)}.{nameof(AdminProductEditInputViewModel.Categoryid)}", "التصنيف المحدد غير صالح.");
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
            var strategy = _context.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                var currentProduct = await _context.Products
                    .Include(p => p.RetailPrices)
                    .Include(p => p.ProductImages)
                    .SingleOrDefaultAsync(p => p.Id == input.Id, HttpContext.RequestAborted);
                if (currentProduct == null)
                    throw new InvalidOperationException($"Product with ID {input.Id} not found.");

                currentProduct.Name = input.Name!.Trim();
                currentProduct.Description = NullIfWhiteSpace(input.Description);
                currentProduct.Price = input.YemeniPrice!.Value;
                currentProduct.YemeniPrice = input.YemeniPrice.Value;
                currentProduct.SaudiPrice = input.SaudiPrice!.Value;
                currentProduct.IsActive = input.IsActive;
                currentProduct.Categoryid = input.Categoryid!.Value;
                currentProduct.Company = NullIfWhiteSpace(input.Company);

                await using var transaction = await _context.Database.BeginTransactionAsync(HttpContext.RequestAborted);
                await _context.Database.ExecuteSqlRawAsync(
                    "SET CONSTRAINTS ux_product_images_product_display_order DEFERRED", HttpContext.RequestAborted);
                var currentPrimary = currentProduct.ProductImages.SingleOrDefault(image => image.IsPrimary);
                var requestedPrimary = imagePlan.SingleOrDefault(item => item.IsPrimary);
                if (currentPrimary != null && requestedPrimary?.ExistingImageId != currentPrimary.Id)
                    currentPrimary.IsPrimary = false;

                // Persist V1 editor values and, when needed, clear the old primary first.
                // The filtered one-primary index is not deferrable.
                await _context.SaveChangesAsync(HttpContext.RequestAborted);

                var retainedIds = imagePlan.Where(item => item.ExistingImageId.HasValue)
                    .Select(item => item.ExistingImageId!.Value).ToHashSet();
                foreach (var removed in currentProduct.ProductImages.Where(image => !retainedIds.Contains(image.Id)).ToList())
                {
                    if (!removedReferences.Contains(removed.ImageReference))
                        removedReferences.Add(removed.ImageReference);
                    _context.ProductImages.Remove(removed);
                }
                await _context.SaveChangesAsync(HttpContext.RequestAborted);

                foreach (var prepared in preparedImages)
                {
                    await _imageService.SavePreparedProductImageAsync(prepared, HttpContext.RequestAborted);
                    if (!writtenImages.Contains(prepared.ImageReference))
                        writtenImages.Add(prepared.ImageReference);
                }

                var occupiedOrders = currentProduct.ProductImages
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
                        Product = currentProduct,
                        ImageReference = preparedImages[newIndex].ImageReference,
                        DisplayOrder = availableOrders.Dequeue(),
                        IsPrimary = false
                    };
                    newImagesByIndex.Add(newIndex, image);
                    _context.ProductImages.Add(image);
                }
                await _context.SaveChangesAsync(HttpContext.RequestAborted);

                long ResolveImageId(ProductImagePlanItem item) => item.ExistingImageId ?? newImagesByIndex[item.NewImageIndex!.Value].Id;
                if (imagePlan.Count > 0)
                {
                    await using var reorderCommand = ((NpgsqlConnection)_context.Database.GetDbConnection()).CreateCommand();
                    reorderCommand.Transaction = (NpgsqlTransaction)transaction.GetDbTransaction();
                    var orderCases = new List<string>();
                    for (var index = 0; index < imagePlan.Count; index++)
                    {
                        orderCases.Add($"WHEN @image_id_{index} THEN @display_order_{index}");
                        reorderCommand.Parameters.AddWithValue($"image_id_{index}", ResolveImageId(imagePlan[index]));
                        reorderCommand.Parameters.AddWithValue($"display_order_{index}", imagePlan[index].DisplayOrder);
                    }
                    reorderCommand.Parameters.AddWithValue("product_id", currentProduct.Id);
                    reorderCommand.CommandText =
                        $"UPDATE product_images SET display_order = CASE id {string.Join(' ', orderCases)} ELSE display_order END WHERE product_id = @product_id";
                    await reorderCommand.ExecuteNonQueryAsync(HttpContext.RequestAborted);
                }

                if (requestedPrimary != null)
                {
                    var requestedPrimaryId = ResolveImageId(requestedPrimary);
                    await _context.Database.ExecuteSqlInterpolatedAsync(
                        $"UPDATE product_images SET is_primary = (id = {requestedPrimaryId}) WHERE product_id = {currentProduct.Id}", HttpContext.RequestAborted);
                }

                currentProduct.Imageurl = requestedPrimary?.Reference(preparedImages, currentProduct.ProductImages);
                await _context.SaveChangesAsync(HttpContext.RequestAborted);
                await transaction.CommitAsync(HttpContext.RequestAborted);
            });

            CleanupNewImages(removedReferences);

            _catalogService.InvalidateMetadataCache();
            _invalidationService.InvalidateHomeShowcase();
            TempData["Success"] = "تم حفظ تعديلات المنتج بنجاح.";
            return RedirectToAction(nameof(Edit), new { id = input.Id });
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

    private static AdminProductEditInputViewModel ToProductEditorViewModel(Product product) => new()
    {
        Id = product.Id,
        Name = product.Name,
        Company = product.Company,
        Description = product.Description,
        YemeniPrice = product.YemeniPrice,
        SaudiPrice = product.SaudiPrice,
        IsActive = product.IsActive,
        Categoryid = product.Categoryid,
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
    }

    private IActionResult RedirectToProductList(string? returnUrl) =>
        !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? Redirect(returnUrl)
            : RedirectToAction(nameof(Index));

    private async Task PopulateCreateOptionsAsync()
    {
        ViewBag.Categoryid = new SelectList(
            await _context.Categories.AsNoTracking().OrderBy(category => category.Name).ToListAsync(),
            "Id",
            "Name");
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

    private void AddModelErrorIfAbsent(string key, string message)
    {
        if (!ModelState.TryGetValue(key, out var entry) || entry.Errors.Count == 0)
            ModelState.AddModelError(key, message);
    }

    private async Task<IActionResult> EditValidationViewAsync(AdminProductEditInputViewModel submitted, Product product)
    {
        var postedKeys = (submitted.ProductImages.ImageOrder ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var postedExistingIds = postedKeys
            .Where(key => key.StartsWith("existing:", StringComparison.Ordinal) && long.TryParse(key[9..], out _))
            .Select(key => long.Parse(key[9..]))
            .ToList();
        var hasExplicitImageState = submitted.ProductImages.RetainedImageIds.Count > 0 ||
                                    submitted.ProductImages.RemovedImageIds.Count > 0 ||
                                    !string.IsNullOrWhiteSpace(submitted.ProductImages.ImageOrder);
        var selectedImages = hasExplicitImageState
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
        submitted.ProductImages.RemovedImageIds = product.ProductImages
            .Where(image => submitted.ProductImages.RetainedImageIds.All(id => id != image.Id))
            .Select(image => image.Id)
            .ToList();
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

    private Task<List<int>> GetHistoricallyUsedRetailPriceIdsAsync(int productId) =>
        _context.ProductRetailPrices
            .Where(price => price.ProductId == productId)
            .Where(price => price.Orderitems.Any() || price.SaleItems.Any())
            .Select(price => price.Id)
            .ToListAsync();

    private bool IsEnabled(string featureCode) => _capabilityEvaluator.IsFeatureEnabled(featureCode);

    private int? GetActorUserId() =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ? userId : null;

    private void ValidateImageCount(AdminProductImagesInputViewModel images, int existingCount, string prefix)
    {
        images.NewImages ??= [];
        images.RetainedImageIds ??= [];
        images.RemovedImageIds ??= [];
        var explicitExistingState = images.RetainedImageIds.Count > 0 || images.RemovedImageIds.Count > 0 ||
                                    !string.IsNullOrWhiteSpace(images.ImageOrder);
        var retainedCount = explicitExistingState ? images.RetainedImageIds.Distinct().Count() : existingCount;
        var total = retainedCount + images.NewImages.Count;
        if (total > 3)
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

        if (orderedKeys.Count > 3)
        {
            AddModelErrorIfAbsent(prefix, "يمكن أن يحتوي المنتج على ثلاث صور كحد أقصى.");
            return null;
        }

        if (orderedKeys.Count == 0)
        {
            if (!string.IsNullOrWhiteSpace(input.PrimaryImageKey))
            {
                AddModelErrorIfAbsent(prefix, "لا يمكن تعيين صورة رئيسية عندما لا توجد صور للمنتج.");
                return null;
            }

            return [];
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

        if (plan.Count(item => item.IsPrimary) == 1)
            return plan;

        AddModelErrorIfAbsent(prefix, "يجب تعيين صورة رئيسية واحدة عند إضافة صور للمنتج.");
        return null;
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

