namespace AlAmwaj.Presentation.ViewModels.Admin;

public sealed class AdminDashboardViewModel
{
    public ProductDashboardSummary? Products { get; init; }
    public CategoryDashboardSummary? Categories { get; init; }
    public bool SettingsEnabled { get; init; }
    public MigrationStatusSnapshot? MigrationStatus { get; init; }
}

public sealed record ProductDashboardSummary(int Total, int Active, int Inactive);

public sealed record CategoryDashboardSummary(int Total);

