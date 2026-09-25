using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AlAmwaj.Core.Capabilities;
using AlAmwaj.Filters;
using AlAmwaj.Models;
using AlAmwaj.Services;
using AlAmwaj.Services.Promotions;
namespace AlAmwaj.Presentation.Controllers;

[ServiceFilter(typeof(SiteStatusFilter))]
[RequireCapability(CapabilityFeatureCodes.OfferCustomerDisplay)]
public class OffersController : Controller
{
    private readonly ProductService _productService;
    private readonly IPromotionEngine _promotionEngine;
    private readonly NeondbContext _context;
    private readonly StoreSettingsService _storeSettingsService;

    public OffersController(
        ProductService productService,
        IPromotionEngine promotionEngine,
        NeondbContext context,
        StoreSettingsService storeSettingsService)
    {
        _productService = productService;
        _promotionEngine = promotionEngine;
        _context = context;
        _storeSettingsService = storeSettingsService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? q,
        int? categoryId,
        string? promoType,
        string? sort = "priority",
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        var selectedCategoryId = categoryId.HasValue && categoryId.Value > 0 ? categoryId : null;
        var allProducts = await _productService.GetAllProductsAsync(selectedCategoryId, inStockOnly: false, search: q, cancellationToken: cancellationToken);
        var categories = await _context.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(cancellationToken);

        // ProductService only attaches promotions that are active at the current UTC instant.
        var query = allProducts.Where(p => p.HasPromotion);

        // Search Filter
        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(p => p.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                                     (p.Category != null && p.Category.Name.Contains(q, StringComparison.OrdinalIgnoreCase)));
        }

        // Category Filter
        if (categoryId.HasValue && categoryId.Value > 0)
        {
            query = query.Where(p => p.Categoryid == categoryId.Value);
        }

        // Promo Type Filter
        if (!string.IsNullOrWhiteSpace(promoType))
        {
            query = query.Where(p => string.Equals(p.PromotionType, promoType, StringComparison.OrdinalIgnoreCase));
        }

        // Sorting
        query = sort switch
        {
            "newest" => query.OrderByDescending(p => p.Createdat),
            "discount_desc" => query.OrderByDescending(p => p.DiscountAmount),
            "price_asc" => query.OrderBy(p => Math.Max(0m, p.SaudiPrice - p.DiscountAmount)),
            "price_desc" => query.OrderByDescending(p => Math.Max(0m, p.SaudiPrice - p.DiscountAmount)),
            _ => query.OrderBy(p => p.PromotionPriority ?? int.MaxValue).ThenByDescending(p => p.DiscountAmount)
        };

        var filteredList = query.ToList();
        int totalItems = filteredList.Count;
        int pageSize = 12;
        int currentPage = Math.Max(1, page);

        var pageItems = filteredList
            .Skip((currentPage - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        var activePromos = await _promotionEngine.GetActivePromotionsAsync(false, cancellationToken);
        var promotionValueCurrency = await _storeSettingsService.GetCurrencyCodeAsync();
        ViewBag.ActiveSpendPromotions = string.Equals(
            promotionValueCurrency,
            CurrencyHelper.CurrencySaudiRiyal,
            StringComparison.OrdinalIgnoreCase)
            ? activePromos.Where(p => p.PromotionType == "SpendAmount").ToList()
            : [];

        var viewModel = new OffersViewModel
        {
            Products = pageItems,
            Categories = categories,
            SearchQuery = q,
            CategoryId = categoryId,
            PromoType = promoType,
            Sort = sort,
            CurrentPage = currentPage,
            PageSize = pageSize,
            TotalItems = totalItems
        };

        return View(viewModel);
    }
}

