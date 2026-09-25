using AlAmwaj.Core.Capabilities;
using AlAmwaj.Filters;
using AlAmwaj.Models.Admin;
using AlAmwaj.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace AlAmwaj.Presentation.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Developer")]
[ServiceFilter(typeof(SiteStatusFilterAdmin))]
public sealed class AuditLogController(
    AuditLogReadService auditLog,
    ICapabilityEvaluator capabilityEvaluator) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        DateOnly? from,
        DateOnly? to,
        int? actorUserId,
        string? action,
        int? entityId,
        string? outcome,
        int page = 1,
        int pageSize = 10)
    {
        if (!capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.StoreAuditLog))
            return Forbid();

        var filters = new AdminAuditLogFilters
        {
            From = from,
            To = to,
            ActorUserId = actorUserId is > 0 ? actorUserId : null,
            Action = AuditLogReadService.NormalizeAction(action),
            EntityId = entityId is > 0 ? entityId : null,
            Outcome = AuditLogReadService.NormalizeOutcome(outcome)
        };

        if (from.HasValue && to.HasValue && from > to)
            ModelState.AddModelError(string.Empty, "يجب أن يكون تاريخ البداية قبل تاريخ النهاية أو مساوياً له.");

        var entries = ModelState.IsValid
            ? await auditLog.QueryAsync(filters, page, pageSize, HttpContext.RequestAborted)
            : new PagedResult<AdminAuditLogItemViewModel>
            {
                CurrentPage = 1,
                PageSize = Math.Clamp(pageSize, 5, 10),
                TotalItems = 0
            };

        return View(new AdminAuditLogViewModel
        {
            Filters = filters,
            Entries = entries,
            ActionOptions = AuditLogReadService.ActionOptions,
            OutcomeOptions = AuditLogReadService.OutcomeOptions
        });
    }
}

