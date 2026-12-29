using SmartDiskCleanup.Core.Models;

namespace SmartDiskCleanup.Core.DTOs;

/// <summary>
/// Persistent user preferences. Safety flags are read-only guarantees enforced by the backend.
/// </summary>
public class AppSettingsDto
{
    public string Key { get; set; } = "default";
    public bool ConfirmBeforeCleanup { get; set; } = true;
    public bool SendToRecycleBin { get; set; } = true;
    public bool ProtectSystemFiles { get; set; } = true;
    public bool RequireExplicitAcknowledgement { get; set; } = true;
    public bool ShowCleanupWarnings { get; set; } = true;
    public long LargeFileThresholdBytes { get; set; } = 100L * 1024 * 1024;
    public long DuplicateMinSizeBytes { get; set; } = 1L * 1024 * 1024;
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
    public DateTime? UpdatedAtUtc { get; set; }

    public static AppSettingsDto FromDocument(AppSettingsDocument doc) => new()
    {
        Key = doc.Key,
        ConfirmBeforeCleanup = doc.ConfirmBeforeCleanup,
        SendToRecycleBin = doc.SendToRecycleBin,
        ProtectSystemFiles = doc.ProtectSystemFiles,
        RequireExplicitAcknowledgement = doc.RequireExplicitAcknowledgement,
        ShowCleanupWarnings = doc.ShowCleanupWarnings,
        LargeFileThresholdBytes = doc.LargeFileThresholdBytes,
        DuplicateMinSizeBytes = doc.DuplicateMinSizeBytes,
        DefaultTempScanScope = doc.DefaultTempScanScope,
        DefaultDriveName = doc.DefaultDriveName,
        DashboardRefreshSeconds = doc.DashboardRefreshSeconds,
        ShowCategoryChart = doc.ShowCategoryChart,
        ShowRecentScans = doc.ShowRecentScans,
        DefaultReportFormat = doc.DefaultReportFormat,
        DefaultHistoryPageSize = doc.DefaultHistoryPageSize,
        IncludeErrorSamplesInReports = doc.IncludeErrorSamplesInReports,
        EnableAnimations = doc.EnableAnimations,
        ReducedMotion = doc.ReducedMotion,
        UpdatedAtUtc = doc.UpdatedAtUtc
    };
}
