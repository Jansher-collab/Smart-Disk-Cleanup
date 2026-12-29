namespace SmartDiskCleanup.Core.Models;

/// <summary>
/// Application settings persisted as metadata in MongoDB. Never stores secrets or file contents.
/// Safety invariants (confirmation, Recycle Bin, protected paths) are always enforced by backend services.
/// </summary>
public class AppSettingsDocument : BaseEntity
{
    public string Key { get; set; } = "default";
    public bool ConfirmBeforeCleanup { get; set; } = true;
    public bool SendToRecycleBin { get; set; } = true;
    public bool ProtectSystemFiles { get; set; } = true;
    public bool RequireExplicitAcknowledgement { get; set; } = true;
    public bool ShowCleanupWarnings { get; set; } = true;
    public long LargeFileThresholdBytes { get; set; } = 100L * 1024 * 1024; // 100 MB
    public long DuplicateMinSizeBytes { get; set; } = 1L * 1024 * 1024; // 1 MB
    public string DefaultTempScanScope { get; set; } = "All";
    public string? DefaultDriveName { get; set; }
    public int DashboardRefreshSeconds { get; set; } = 60;
    public bool ShowCategoryChart { get; set; } = true;
    public bool ShowRecentScans { get; set; } = true;
    public string DefaultReportFormat { get; set; } = "csv";
    public int DefaultHistoryPageSize { get; set; } = 20;
    public bool IncludeErrorSamplesInReports { get; set; }
    public bool EnableAnimations { get; set; } = true;
    public bool ReducedMotion { get; set; }
}
