using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using AlAmwaj.Filters;
using AlAmwaj.Models;
using AlAmwaj.Services;
using AlAmwaj.Services.Caching;
using AlAmwaj.Core.Capabilities;
using AlAmwaj.Presentation.ViewModels.Storefront;
namespace AlAmwaj.Presentation.Controllers;

[ServiceFilter(typeof(SiteStatusFilter))]
public class HomeController : Controller
{
    private readonly NeondbContext _context;
    private readonly IVisitService _visitService;
    private readonly StoreSettingsService _storeSettingsService;
    private readonly ProductCatalogService _catalogService;
    private readonly ProductService _productService;
    private readonly IStorefrontCacheService _storefrontCacheService;
    private readonly ICapabilityEvaluator _capabilityEvaluator;

    public HomeController(
        NeondbContext context,
        IVisitService visitService,
        StoreSettingsService storeSettingsService,
        ProductCatalogService catalogService,
        ProductService productService,
        IStorefrontCacheService storefrontCacheService,
        ICapabilityEvaluator capabilityEvaluator)
    {
        _context = context;
        _visitService = visitService;
        _storeSettingsService = storeSettingsService;
        _catalogService = catalogService;
        _productService = productService;
        _storefrontCacheService = storefrontCacheService;
        _capabilityEvaluator = capabilityEvaluator;
    }

    [OutputCache(PolicyName = "StorefrontHome")]
    public async Task<IActionResult> Index(int? categoryId)
    {
        var canViewProducts = _capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.ProductView);
        var showcase = canViewProducts
            ? await _storefrontCacheService.GetHomeShowcaseAsync(HttpContext.RequestAborted)
            : null;
        var categoriesFromDb = (await _catalogService.GetCategoriesAsync(HttpContext.RequestAborted)).ToList();
        var brands = canViewProducts && _capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.ProductBrands)
            ? (await _catalogService.GetBrandsAsync(HttpContext.RequestAborted)).ToList()
            : [];

        var model = new HomeIndexViewModel
        {
            NewArrivals = showcase?.GetNewArrivalProducts() ?? [],
            HeroSlides = showcase?.GetHeroSlideProducts() ?? [],
            BestSellingProducts = showcase?.GetBestSellingProducts() ?? [],
            Brands = brands,
            Categories = categoriesFromDb,
            StoreSettings = await _storeSettingsService.GetSettingsAsync()
        };
        if (_capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.OfferDiscountPricing))
        {
            await _productService.AttachPromotionsDataAsync(
                model.NewArrivals.Concat(model.BestSellingProducts),
                HttpContext.RequestAborted);
        }
        ViewBag.SelectedCategoryId = categoryId;

        if (categoryId.HasValue)
        {
            var selectedCategory = model.Categories.FirstOrDefault(c => c.Id == categoryId.Value);
            ViewBag.SelectedCategoryName = selectedCategory?.Name;
        }

        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult NotFoundPage(int? statusCode)
    {
        var effectiveStatus = statusCode ?? Response.StatusCode;
        if (effectiveStatus is not (403 or 404))
        {
            effectiveStatus = 404;
        }
        Response.StatusCode = effectiveStatus;

        if (IsAjaxOrJsonRequest(Request))
        {
            return Json(new
            {
                success = false,
                statusCode = effectiveStatus,
                message = effectiveStatus == 403
                    ? "هذه الميزة معطلة مؤقتاً في لوحة التحكم."
                    : "الصفحة أو الميزة غير متوفرة."
            });
        }

        ViewBag.StatusCode = effectiveStatus;
        ViewBag.IsFeatureForbidden = effectiveStatus == 403;

        return View("NotFound");
    }

    private static bool IsAjaxOrJsonRequest(HttpRequest request)
    {
        if (request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)) return true;
        if (request.Headers["X-Requested-With"].Any(v => string.Equals(v, "XMLHttpRequest", StringComparison.OrdinalIgnoreCase))) return true;
        if (request.Headers.Accept.Any(v => v?.Contains("application/json", StringComparison.OrdinalIgnoreCase) == true)) return true;
        return request.ContentType?.StartsWith("application/json", StringComparison.OrdinalIgnoreCase) == true;
    }

    [AllowAnonymous]
    [HttpGet("/loaderio-28d9e645-9e19-4838-aed4-83651e1bd576.txt")]
    public IActionResult LoaderIoVerification()
    {
        return Content(
            "loaderio-28d9e645-9e19-4838-aed4-83651e1bd576",
            "text/plain"
        );
    }
}

