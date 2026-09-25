using System.Text.Json;
using AlAmwaj.Models;
using AlAmwaj.Models.Admin;
using Microsoft.EntityFrameworkCore;
namespace AlAmwaj.Application.Services;

public sealed class AuditLogReadService(NeondbContext context)
{
    public static readonly IReadOnlyList<AdminAuditFilterOption> ActionOptions =
    [
        new("ProductDelete", "حذف منتج"),
        new("ProductUndo", "استعادة منتج"),
        new("CategoryDelete", "حذف تصنيف")
    ];

    public static readonly IReadOnlyList<AdminAuditFilterOption> OutcomeOptions =
    [
        new("Success", "ناجحة"),
        new("BlockedByOrders", "مرفوضة لوجود طلبات"),
        new("BlockedBySales", "مرفوضة لوجود مبيعات"),
        new("Expired", "انتهت مهلة الاستعادة"),
        new("InvalidSnapshot", "بيانات الاستعادة غير صالحة"),
        new("ProductIdConflict", "تعارض معرّف المنتج"),
        new("CategoryMissing", "التصنيف غير موجود"),
        new("MissingImage", "صورة الاستعادة غير متاحة")
    ];

    private static readonly HashSet<string> AllowedActions =
        ActionOptions.Select(option => option.Value).ToHashSet(StringComparer.Ordinal);
    private static readonly HashSet<string> AllowedOutcomes =
        OutcomeOptions.Select(option => option.Value).ToHashSet(StringComparer.Ordinal);
    private static readonly TimeSpan StoreOffset = TimeSpan.FromHours(3);

    public async Task<PagedResult<AdminAuditLogItemViewModel>> QueryAsync(
        AdminAuditLogFilters filters,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        pageSize = Math.Clamp(pageSize, 5, 10);
        page = Math.Max(page, 1);

        var query = context.AuditEntries.AsNoTracking()
            .Where(audit =>
                (audit.EntityType == "Product" &&
                    (audit.Action == "ProductDelete" || audit.Action == "ProductUndo")) ||
                (audit.EntityType == "Category" && audit.Action == "CategoryDelete"));

        if (filters.From.HasValue)
        {
            var fromUtc = filters.From.Value == DateOnly.MinValue
                ? DateTimeOffset.MinValue
                : new DateTimeOffset(filters.From.Value.ToDateTime(TimeOnly.MinValue), StoreOffset).ToUniversalTime();
            query = query.Where(entry => entry.OccurredAtUtc >= fromUtc);
        }

        if (filters.To.HasValue && filters.To.Value != DateOnly.MaxValue)
        {
            var toUtcExclusive = new DateTimeOffset(filters.To.Value.AddDays(1).ToDateTime(TimeOnly.MinValue), StoreOffset).ToUniversalTime();
            query = query.Where(entry => entry.OccurredAtUtc < toUtcExclusive);
        }

        if (filters.ActorUserId is > 0)
            query = query.Where(entry => entry.ActorUserId == filters.ActorUserId);
        if (filters.EntityId is > 0)
        {
            var entityIdentifier = filters.EntityId.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            query = query.Where(entry => entry.EntityIdentifier == entityIdentifier);
        }
        if (!string.IsNullOrWhiteSpace(filters.Action) && AllowedActions.Contains(filters.Action))
            query = query.Where(entry => entry.Action == filters.Action);
        if (!string.IsNullOrWhiteSpace(filters.Outcome) && AllowedOutcomes.Contains(filters.Outcome))
            query = query.Where(entry => entry.Outcome == filters.Outcome);

        var totalItems = await query.CountAsync(cancellationToken);
        var totalPages = totalItems == 0 ? 1 : (int)Math.Ceiling(totalItems / (double)pageSize);
        var currentPage = Math.Clamp(page, 1, totalPages);
        var rows = await query
            .OrderByDescending(entry => entry.OccurredAtUtc)
            .ThenByDescending(entry => entry.Id)
            .Skip((currentPage - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        var actorIds = rows.Where(entry => entry.ActorUserId.HasValue)
            .Select(entry => entry.ActorUserId!.Value)
            .Distinct()
            .ToList();
        var actorNames = actorIds.Count == 0
            ? new Dictionary<int, string>()
            : await context.Users.AsNoTracking()
                .Where(user => actorIds.Contains(user.Id))
                .ToDictionaryAsync(user => user.Id, user => user.Name, cancellationToken);

        return new PagedResult<AdminAuditLogItemViewModel>
        {
            Items = rows.Select(row => ToViewModel(
                row,
                row.ActorUserId.HasValue && actorNames.TryGetValue(row.ActorUserId.Value, out var actorName)
                    ? actorName
                    : null)).ToList(),
            CurrentPage = currentPage,
            PageSize = pageSize,
            TotalItems = totalItems
        };
    }

    public static string? NormalizeAction(string? value) => NormalizeOption(value, AllowedActions);
    public static string? NormalizeOutcome(string? value) => NormalizeOption(value, AllowedOutcomes);

    private static string? NormalizeOption(string? value, HashSet<string> allowed)
    {
        var normalized = value?.Trim();
        return !string.IsNullOrEmpty(normalized) && allowed.Contains(normalized) ? normalized : null;
    }

    private static AdminAuditLogItemViewModel ToViewModel(AuditEntry row, string? actorName)
    {
        var entityId = int.TryParse(row.EntityIdentifier, out var parsedEntityId) && parsedEntityId > 0
            ? parsedEntityId
            : (int?)null;
        var (outcomeLabel, outcomeTone) = OutcomePresentation(row.Outcome);

        return new AdminAuditLogItemViewModel
        {
            Id = row.Id,
            OccurredAt = row.OccurredAtUtc.ToOffset(StoreOffset),
            ActorUserId = row.ActorUserId,
            ActorDisplay = SafeText(actorName, 100) ??
                (row.ActorUserId.HasValue ? $"مستخدم رقم {row.ActorUserId.Value}" : "غير متاح"),
            ActionCode = SafeCode(row.Action),
            ActionLabel = ActionLabel(row.Action),
            EntityTypeCode = SafeCode(row.EntityType),
            EntityLabel = row.EntityType == "Category" ? "تصنيف" : "منتج",
            EntityId = entityId,
            OutcomeCode = SafeCode(row.Outcome),
            OutcomeLabel = outcomeLabel,
            OutcomeTone = outcomeTone,
            SnapshotCorrelationId = row.SnapshotCorrelationId,
            ContextItems = SanitizeContext(row.Context)
        };
    }

    private static string ActionLabel(string action) => action switch
    {
        "ProductDelete" => "حذف منتج",
        "ProductUndo" => "استعادة منتج",
        "CategoryDelete" => "حذف تصنيف",
        _ => "عملية تدقيق"
    };

    private static (string Label, string Tone) OutcomePresentation(string outcome) => outcome switch
    {
        "Success" => ("ناجحة", "success"),
        "BlockedByOrders" => ("مرفوضة لوجود طلبات", "danger"),
        "BlockedBySales" => ("مرفوضة لوجود مبيعات", "danger"),
        "Expired" => ("انتهت مهلة الاستعادة", "neutral"),
        "InvalidSnapshot" => ("بيانات الاستعادة غير صالحة", "danger"),
        "ProductIdConflict" => ("تعارض معرّف المنتج", "danger"),
        "CategoryMissing" => ("التصنيف غير موجود", "danger"),
        "MissingImage" => ("صورة الاستعادة غير متاحة", "danger"),
        _ => ("نتيجة مسجلة", "neutral")
    };

    private static IReadOnlyList<AdminAuditContextItemViewModel> SanitizeContext(string? contextJson)
    {
        if (string.IsNullOrWhiteSpace(contextJson))
            return [];

        try
        {
            using var document = JsonDocument.Parse(contextJson);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                return [];

            var items = new List<AdminAuditContextItemViewModel>(3);
            if (document.RootElement.TryGetProperty("blockedByOrders", out var blockedByOrders) &&
                blockedByOrders.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                items.Add(new("ارتباط بطلبات", blockedByOrders.GetBoolean() ? "نعم" : "لا"));
            }
            if (document.RootElement.TryGetProperty("blockedBySales", out var blockedBySales) &&
                blockedBySales.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                items.Add(new("ارتباط بمبيعات", blockedBySales.GetBoolean() ? "نعم" : "لا"));
            }
            if (document.RootElement.TryGetProperty("expiresAtUtc", out var expiresAt) &&
                expiresAt.ValueKind == JsonValueKind.String &&
                expiresAt.TryGetDateTimeOffset(out var expiry))
            {
                items.Add(new("انتهاء مهلة الاستعادة", expiry.ToOffset(StoreOffset).ToString("yyyy/MM/dd HH:mm")));
            }
            return items;
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static string SafeCode(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "Unknown";
        var filtered = new string(value.Where(character =>
            char.IsAsciiLetterOrDigit(character) || character is '_' or '-' or '.').Take(100).ToArray());
        return string.IsNullOrEmpty(filtered) ? "Unknown" : filtered;
    }

    private static string? SafeText(string? value, int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        var filtered = new string(value.Where(character => !char.IsControl(character)).Take(maximumLength).ToArray()).Trim();
        return string.IsNullOrEmpty(filtered) ? null : filtered;
    }
}

