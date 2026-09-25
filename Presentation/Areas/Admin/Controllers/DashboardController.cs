using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AlAmwaj.Filters;
using AlAmwaj.Models;
using AlAmwaj.Models.Admin;
using AlAmwaj.Services;
using AlAmwaj.Core.Capabilities;
namespace AlAmwaj.Presentation.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Developer")]
[ServiceFilter(typeof(SiteStatusFilterAdmin))]
public class DashboardController : Controller
{
    private readonly NeondbContext _context;
    private readonly MigrationStateTracker _migrationTracker;
    private readonly DatabaseMigrationCoordinator _migrationCoordinator;
    private readonly ILogger<DashboardController> _logger;
    private readonly ICapabilityEvaluator _capabilityEvaluator;

    public DashboardController(
        NeondbContext context,
        MigrationStateTracker migrationTracker,
        DatabaseMigrationCoordinator migrationCoordinator,
        ILogger<DashboardController> logger,
        ICapabilityEvaluator capabilityEvaluator)
    {
        _context = context;
        _migrationTracker = migrationTracker;
        _migrationCoordinator = migrationCoordinator;
        _logger = logger;
        _capabilityEvaluator = capabilityEvaluator;
    }
    public async Task<IActionResult> Index()
    {
        if (!IsDashboardEnabled())
        {
            return Forbid();
        }

        var productsEnabled = _capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.ProductView);
        var categoriesEnabled = _capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.CategoryView);
        var settingsEnabled = _capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.StoreSettings);

        ProductDashboardSummary? productSummary = null;
        if (productsEnabled)
        {
            var totals = await _context.Products
                .AsNoTracking()
                .GroupBy(_ => 1)
                .Select(group => new
                {
                    Total = group.Count(),
                    Active = group.Count(product => product.IsActive),
                    Inactive = group.Count(product => !product.IsActive)
                })
                .SingleOrDefaultAsync(HttpContext.RequestAborted);

            productSummary = new ProductDashboardSummary(
                totals?.Total ?? 0,
                totals?.Active ?? 0,
                totals?.Inactive ?? 0);
        }

        CategoryDashboardSummary? categorySummary = null;
        if (categoriesEnabled)
        {
            categorySummary = new CategoryDashboardSummary(
                await _context.Categories
                    .AsNoTracking()
                    .CountAsync(HttpContext.RequestAborted));
        }

        var model = new AdminDashboardViewModel
        {
            Products = productSummary,
            Categories = categorySummary,
            SettingsEnabled = settingsEnabled,
            MigrationStatus = _migrationTracker.GetSnapshot()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TriggerManualSync()
    {
        if (!IsDashboardEnabled())
        {
            return Forbid();
        }

        var (success, errorMessage) = await _migrationCoordinator.ExecuteControlledMigrationAsync();
        if (success)
        {
            TempData["Success"] = "تمت ترقية ومزامنة جميع قواعد البيانات بنجاح تحت حماية القفل الموزع.";
        }
        else
        {
            _logger.LogError("Admin Dashboard: فشلت عملية الترقية اليدوية لقواعد البيانات: {Error}", errorMessage);

            if (errorMessage != null && errorMessage.Contains("قيد التنفيذ"))
            {
                TempData["Error"] = "عملية الترقية قيد التنفيذ حالياً بواسطة مشغل أو خادم آخر. يرجى الانتظار.";
            }
            else
            {
                TempData["Error"] = "تعذرت مزامنة قواعد البيانات. يرجى مراجعة سجلات الخادم للمزيد من التفاصيل.";
            }
        }

        return RedirectToAction(nameof(Index));
    }

    private bool IsDashboardEnabled() =>
        _capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.StoreDashboard);
}

