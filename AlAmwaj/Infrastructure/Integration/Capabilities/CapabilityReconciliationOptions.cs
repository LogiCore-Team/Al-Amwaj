namespace AlAmwaj.Infrastructure.Integration.Capabilities;

public sealed class CapabilityReconciliationOptions
{
    public const string SectionName = "AlAmwajIntegration";
    public const int ApprovedIntervalMinutes = 30;
    public const int ApprovedHttpTimeoutSeconds = 10;
    public const int ResponseSizeLimitBytes = 64 * 1024;

    public int SiteId { get; set; } = 3;
    public string? ControlPanelBaseUrl { get; set; }
    public string? SnapshotApiKey { get; set; }
    public int ReconciliationIntervalMinutes { get; set; } = ApprovedIntervalMinutes;
    public int SnapshotHttpTimeoutSeconds { get; set; } = ApprovedHttpTimeoutSeconds;
}

