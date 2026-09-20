namespace AlAmwaj.Models.Admin;

public sealed class AdminDashboardViewModel
{
    public ProductDashboardSummary? Products { get; init; }
    public CategoryDashboardSummary? Categories { get; init; }
    public bool SettingsEnabled { get; init; }
    public AlAmwaj.Services.MigrationStatusSnapshot? MigrationStatus { get; init; }
}

public sealed record ProductDashboardSummary(int Total, int Active, int Inactive);

public sealed record CategoryDashboardSummary(int Total);
