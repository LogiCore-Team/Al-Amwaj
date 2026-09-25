namespace AlAmwaj.Presentation.ViewModels.Storefront;

public sealed record SiteMaintenanceViewModel(
    string SiteName,
    string SiteUrlText,
    Uri? ClickableSiteUrl,
    DateOnly StartDate,
    DateOnly EndDate,
    int OriginalDurationDays);

