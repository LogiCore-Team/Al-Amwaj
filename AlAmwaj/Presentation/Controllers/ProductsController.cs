using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AlAmwaj.Core.Capabilities;
using AlAmwaj.Filters;
using AlAmwaj.Models;
using AlAmwaj.Services;
namespace AlAmwaj.Presentation.Controllers;

[ServiceFilter(typeof(SiteStatusFilter))]
public class ProductsController : Controller
{
    private readonly NeondbContext _context;
    private readonly ProductCatalogService _catalogService;
    private readonly ProductService _productService;
    private readonly ICapabilityEvaluator _capabilityEvaluator;

    public ProductsController(
        NeondbContext context,
        ProductCatalogService catalogService,
        ProductService productService,
        ICapabilityEvaluator capabilityEvaluator)
    {
        _context = context;
        _catalogService = catalogService;
        _productService = productService;
        _capabilityEvaluator = capabilityEvaluator;
    }

    public async Task<IActionResult> Index(ProductsCatalogRequest request, CancellationToken cancellationToken)
    {
        if (!_capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.ProductView))
        {
            return NotFound();
        }

        var hasCategoryFilter = (request.CategoryId.HasValue && request.CategoryId.Value != -100) ||
                                (request.CategoryIds != null && request.CategoryIds.Length > 0);
        if (hasCategoryFilter && !_capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.CategoryProductsView))
        {
            return NotFound();
        }

        if (!_capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.ProductSearchFilter))
        {
            ResetSearchAndFilters(request);
            ModelState.Clear();
        }
        else
        {
            if (!_capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.ProductBrands))
            {
                request.Brand = [];
                ModelState.Remove(nameof(ProductsCatalogRequest.Brand));
            }

            if (!_capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.RetailSelling))
            {
                request.Retail = "all";
                request.RetailSize = [];
                ModelState.Remove(nameof(ProductsCatalogRequest.Retail));
                ModelState.Remove(nameof(ProductsCatalogRequest.RetailSize));
            }
        }

        if (!ModelState.IsValid)
        {
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return BadRequest(ModelState);

            request.MinPrice = null;
            request.MaxPrice = null;
        }

        var model = await _catalogService.GetCatalogAsync(request, cancellationToken);
        if (!_capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.RetailSelling))
        {
            foreach (var product in model.Products)
                product.RetailPrices = [];
        }

        if (_capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.OfferDiscountPricing))
        {
            await _productService.AttachPromotionsDataAsync(model.Products, cancellationToken);
        }
        return View(model);
    }

    public async Task<IActionResult> Details(int id)
    {
        if (!_capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.ProductView))
            return NotFound();

        // تعرض فقط المنتجات النشطة
        var product = (await _context.Products
            .Where(p => p.Id == id && p.IsActive)
            .ToProductCardsAsync(HttpContext.RequestAborted))
            .SingleOrDefault();
        if (product == null)
        {
            return new ViewResult
            {
                ViewName = "NotFound",
                StatusCode = StatusCodes.Status404NotFound
            };
        }
        product.RetailPrices = _capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.RetailSelling)
            ? ProductRetailAvailability.GetCustomerUsablePrices(product).ToList()
            : [];
        if (_capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.OfferDiscountPricing))
        {
            await _productService.AttachPromotionDataAsync(product, cancellationToken: HttpContext.RequestAborted);
        }

        // جلب منتجات مشابهة نشطة من نفس التصنيف
        var relatedProducts = await _context.Products
            .Where(p => p.IsActive && p.Categoryid == product.Categoryid && p.Id != product.Id)
            .Take(4)
            .ToProductCardsAsync(HttpContext.RequestAborted);

        if (relatedProducts.Any() && _capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.OfferDiscountPricing))
        {
            await _productService.AttachPromotionsDataAsync(relatedProducts, HttpContext.RequestAborted);
        }
        ViewData["RelatedProducts"] = relatedProducts;

        ViewData["FooterCategories"] = await _catalogService.GetCategoriesAsync(HttpContext.RequestAborted);
        return View(product);
    }

    [HttpGet]
    public async Task<IActionResult> RecentlyViewed([FromQuery] int[] ids)
    {
        if (!_capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.ProductView))
            return NotFound();

        if (ids == null || ids.Length == 0)
            return PartialView("_RecentlyViewedCard", new List<Product>());

        var validIds = ids.Where(id => id > 0).Distinct().Take(6).ToList();
        if (!validIds.Any())
            return PartialView("_RecentlyViewedCard", new List<Product>());

        var products = await _context.Products
            .Where(p => validIds.Contains(p.Id) && p.IsActive)
            .ToProductCardsAsync(HttpContext.RequestAborted);

        var orderedProducts = new List<Product>();
        foreach (var id in validIds)
        {
            var p = products.FirstOrDefault(x => x.Id == id);
            if (p != null)
            {
                p.RetailPrices = _capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.RetailSelling)
                    ? ProductRetailAvailability.GetCustomerUsablePrices(p).ToList()
                    : [];
                orderedProducts.Add(p);
            }
        }
        if (_capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.OfferDiscountPricing))
        {
            await _productService.AttachPromotionsDataAsync(orderedProducts, HttpContext.RequestAborted);
        }

        return PartialView("_RecentlyViewedCard", orderedProducts);
    }

    private static void ResetSearchAndFilters(ProductsCatalogRequest request)
    {
        request.Search = null;
        request.CategoryIds = [];
        request.Brand = [];
        request.MinPrice = null;
        request.MaxPrice = null;
        request.Retail = "all";
        request.Availability = "all";
        request.RetailSize = [];
        request.Sort = "newest";
    }
}


