using Microsoft.AspNetCore.Mvc;
using AlAmwaj.Core.Capabilities;
using AlAmwaj.Filters;
using AlAmwaj.Services.Caching;
using AlAmwaj.Presentation.ViewModels.Storefront;

namespace AlAmwaj.Presentation.Controllers;

[ServiceFilter(typeof(SiteStatusFilter))]
public class CategoriesController : Controller
{
    private readonly IStorefrontCacheService _storefrontCacheService;
    private readonly ICapabilityEvaluator _capabilityEvaluator;

    public CategoriesController(
        IStorefrontCacheService storefrontCacheService,
        ICapabilityEvaluator capabilityEvaluator)
    {
        _storefrontCacheService = storefrontCacheService;
        _capabilityEvaluator = capabilityEvaluator;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] int page = 1, [FromQuery] int pageSize = 12)
    {
        if (!_capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.CategoryView))
        {
            return NotFound();
        }

        var allCategorySummaries = await _storefrontCacheService.GetCategoriesListAsync(HttpContext.RequestAborted);
        var totalItems = allCategorySummaries.Count;
        var effectivePageSize = pageSize is > 0 and <= 48 ? pageSize : 12;
        var currentPage = Math.Max(1, page);

        var pageItems = allCategorySummaries
            .Skip((currentPage - 1) * effectivePageSize)
            .Take(effectivePageSize)
            .ToList();

        var viewModel = new CategoriesIndexViewModel
        {
            Categories = pageItems,
            CurrentPage = currentPage,
            PageSize = effectivePageSize,
            TotalItems = totalItems
        };

        return View(viewModel);
    }
}

