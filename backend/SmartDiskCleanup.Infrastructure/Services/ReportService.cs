using System.Globalization;
using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Enums;
using SmartDiskCleanup.Core.Exceptions;
using SmartDiskCleanup.Core.Interfaces;
using SmartDiskCleanup.Core.Models;
using SmartDiskCleanup.Infrastructure.Helpers;

namespace SmartDiskCleanup.Infrastructure.Services;

/// <summary>
/// Builds storage reports and analytics strictly from persisted MongoDB metadata and live drive capacity.
/// Never fabricates unavailable results and clearly separates recycled file size from freed disk space.
/// </summary>
public sealed class ReportService : IReportService
{
    private const int MaxOperationsInReport = 50;
    private const int MaxTopFiles = 10;

    private readonly IDriveInfoService _driveInfo;
    private readonly IScanHistoryRepository _scans;
    private readonly IScanFindingsRepository _findings;
    private readonly IRepository<CleanupRecord> _cleanups;
    private readonly ISettingsService _settings;

    public ReportService(
        IDriveInfoService driveInfo,
        IScanHistoryRepository scans,
        IScanFindingsRepository findings,
        IRepository<CleanupRecord> cleanups,
        ISettingsService settings)
    {
        _driveInfo = driveInfo;
        _scans = scans;
        _findings = findings;
        _cleanups = cleanups;
        _settings = settings;
    }

    public async Task<StorageReportDto> BuildStorageReportAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var (scanRecords, cleanupRecords, settings) = await LoadDataAsync(cancellationToken);
        var driveInfo = GetLiveDrives();

        var report = new StorageReportDto
        {
            GeneratedAtUtc = now,
            LiveStorage = BuildLiveStorage(driveInfo, now),
            DriveReports = BuildDriveReports(scanRecords),
            CategoryBreakdown = BuildCategoryBreakdown(scanRecords),
            LargeFilesSummary = await BuildFindingSummaryAsync(scanRecords, "LargeFiles", cancellationToken),
            TempFilesSummary = await BuildFindingSummaryAsync(scanRecords, "TempFiles", cancellationToken),
            DuplicatesSummary = await BuildDuplicateSummaryAsync(scanRecords, cancellationToken),
            HistoricalSummary = BuildHistoricalSummary(scanRecords, cleanupRecords),
            Notes = BuildNotes()
        };

        var orderedCleanups = cleanupRecords
            .OrderByDescending(r => r.StartedAtUtc ?? r.CreatedAtUtc)
            .ToList();

        var operations = orderedCleanups
            .Select(r =>
            {
                var item = HistoryMapping.ToItem(r);
                return new CleanupReportOperationDto
                {
                    CleanupId = item.CleanupId,
                    ScanId = item.ScanId,
                    Status = item.Status,
                    DriveName = item.DriveName,
                    StartedAtUtc = item.StartedAtUtc,
                    CompletedAtUtc = item.CompletedAtUtc,
                    FilesSucceeded = item.FilesSucceeded,
                    FilesSkipped = item.FilesSkipped,
                    FilesFailed = item.FilesFailed,
                    BytesReclaimed = item.BytesReclaimed,
                    BytesBefore = item.BytesBefore,
                    BytesAfter = item.BytesAfter,
                    ObservedFreeSpaceChange = item.ObservedFreeSpaceChange,
                    ErrorSamples = settings.IncludeErrorSamplesInReports ? r.CleanupErrors.ToList() : [],
                    Summary = item.Summary
                };
            })
            .ToList();

        report.CleanupOperations = operations.Take(MaxOperationsInReport).ToList();
        report.CleanupSummary = new CleanupReportSummaryDto
        {
            OperationCount = orderedCleanups.Count,
            FilesSucceeded = orderedCleanups.Sum(r => r.FilesDeleted),
            FilesSkipped = orderedCleanups.Sum(r => r.FilesSkipped),
            FilesFailed = orderedCleanups.Sum(r => r.FilesFailed),
            BytesReclaimed = orderedCleanups.Sum(r => r.BytesReclaimed),
            ReliableBeforeAfterCount = orderedCleanups.Count(r => r.BytesBefore > 0 && r.BytesAfter > 0)
        };

        return report;
    }

    public async Task<AnalyticsDto> BuildAnalyticsAsync(CancellationToken cancellationToken = default)
    {
        var (scanRecords, cleanupRecords, _) = await LoadDataAsync(cancellationToken);
        var driveInfo = GetLiveDrives();

        var completedCapacityScans = scanRecords
            .Where(r => r.ScanType == "Drive" && r.Status == nameof(ScanStatus.Completed) && r.DriveTotalBytes > 0)
            .Select(r => (Record: r, DateKey: DateKey(r.CompletedAtUtc ?? r.StartedAtUtc ?? r.CreatedAtUtc)))
            .GroupBy(x => (x.DateKey, Drive: x.Record.Drive ?? "Unknown"))
            .Select(g => g.OrderByDescending(x => x.Record.CompletedAtUtc ?? x.Record.StartedAtUtc).First().Record)
            .OrderBy(r => r.CompletedAtUtc ?? r.StartedAtUtc ?? r.CreatedAtUtc)
            .Select(r => new StorageTrendPointDto
            {
                Date = DateKey(r.CompletedAtUtc ?? r.StartedAtUtc ?? r.CreatedAtUtc),
                ScanId = r.Id,
                Drive = r.Drive ?? "Unknown",
                ScannedAtUtc = r.CompletedAtUtc ?? r.StartedAtUtc,
                TotalBytes = r.DriveTotalBytes,
                UsedBytes = r.DriveUsedBytes,
                FreeBytes = r.DriveFreeBytes,
                UsagePercent = r.UsagePercent
            })
            .ToList();

        var scanActivity = scanRecords
            .GroupBy(r => DateKey(r.StartedAtUtc ?? r.CreatedAtUtc))
            .OrderBy(g => g.Key)
            .Select(g => new DailyScanActivityDto
            {
                Date = g.Key,
                Total = g.Count(),
                ByType = g.GroupBy(r => r.ScanType)
                    .ToDictionary(k => k.Key, k => k.Count())
            })
            .ToList();

        var cleanupActivity = cleanupRecords
            .GroupBy(r => DateKey(r.StartedAtUtc ?? r.CreatedAtUtc))
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var items = g.ToList();
                return new DailyCleanupActivityDto
                {
                    Date = g.Key,
                    Operations = items.Count,
                    FilesSucceeded = items.Sum(r => r.FilesDeleted),
                    FilesSkipped = items.Sum(r => r.FilesSkipped),
                    FilesFailed = items.Sum(r => r.FilesFailed),
                    BytesReclaimed = items.Sum(r => r.BytesReclaimed)
                };
            })
            .ToList();

        return new AnalyticsDto
        {
            GeneratedAtUtc = DateTime.UtcNow,
            HasData = scanRecords.Count > 0 || cleanupRecords.Count > 0 || driveInfo.Count > 0,
            HistoricalSummary = BuildHistoricalSummary(scanRecords, cleanupRecords),
            StorageUsageTrend = completedCapacityScans,
            ScanActivity = scanActivity,
            CleanupActivity = cleanupActivity,
            RecycledSizeTrend = cleanupActivity.Select(a => new DailyBytesDto
            {
                Date = a.Date,
                BytesReclaimed = a.BytesReclaimed,
                Operations = a.Operations
            }).ToList(),
            CategoryDistribution = BuildCategoryBreakdown(scanRecords)?.Categories.ToList() ?? [],
            DriveComparison = driveInfo.Select(d => new DriveComparisonDto
            {
                Name = d.Name,
                Label = d.Label,
                TotalBytes = d.TotalBytes,
                UsedBytes = d.UsedBytes,
                FreeBytes = d.FreeBytes,
                UsagePercent = d.UsagePercent,
                IsReady = d.IsReady
            }).ToList(),
            Notes = BuildNotes()
        };
    }

    public async Task<ExportFileDto> ExportReportAsync(
        string format,
        CancellationToken cancellationToken = default)
    {
        var normalized = format?.Trim().ToLowerInvariant();
        if (normalized is not ("csv" or "pdf"))
            throw new ValidationException("Export format must be 'csv' or 'pdf'.");

        // Build once so exported values always match the displayed report.
        var report = await BuildStorageReportAsync(cancellationToken);
        var bytes = normalized == "csv" ? ReportExportWriter.BuildCsv(report) : ReportExportWriter.BuildPdf(report);
        var stamp = report.GeneratedAtUtc.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);

        return new ExportFileDto
        {
            FileName = $"SmartDiskCleanup-Report-{stamp}.{normalized}",
            ContentType = normalized == "csv" ? "text/csv; charset=utf-8" : "application/pdf",
            Content = bytes
        };
    }

    private async Task<(IReadOnlyList<ScanRecord> Scans, IReadOnlyList<CleanupRecord> Cleanups, AppSettingsDto Settings)>
        LoadDataAsync(CancellationToken cancellationToken)
    {
        var scans = await _scans.GetAllAsync(cancellationToken);
        var cleanups = await _cleanups.GetAllAsync(cancellationToken);
        var settings = await _settings.GetAsync(cancellationToken);
        return (scans, cleanups, settings);
    }

    private IReadOnlyList<DriveInfoDto> GetLiveDrives()
    {
        try
        {
            return _driveInfo.GetDrives();
        }
        catch
        {
            return [];
        }
    }

    private static LiveStorageSnapshotDto? BuildLiveStorage(IReadOnlyList<DriveInfoDto> drives, DateTime now)
    {
        if (drives.Count == 0) return null;
        var ready = drives.Where(d => d.IsReady).ToList();
        return new LiveStorageSnapshotDto
        {
            GeneratedAtUtc = now,
            DriveCount = drives.Count,
            ReadyDriveCount = ready.Count,
            TotalBytes = ready.Sum(d => d.TotalBytes),
            UsedBytes = ready.Sum(d => d.UsedBytes),
            FreeBytes = ready.Sum(d => d.FreeBytes),
            UsagePercent = ready.Sum(d => d.TotalBytes) > 0
                ? Math.Round(ready.Sum(d => d.UsedBytes) * 100d / ready.Sum(d => d.TotalBytes), 1)
                : 0,
            Drives = drives
        };
    }

    private static List<DriveReportDto> BuildDriveReports(IReadOnlyList<ScanRecord> scans)
    {
        return scans
            .Where(r => r.ScanType == "Drive" && r.Status == nameof(ScanStatus.Completed))
            .GroupBy(r => r.Drive ?? r.RootPath ?? "Unknown", StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderByDescending(r => r.CompletedAtUtc ?? r.StartedAtUtc ?? r.CreatedAtUtc).First())
            .OrderBy(r => r.Drive, StringComparer.OrdinalIgnoreCase)
            .Select(r => new DriveReportDto
            {
                Drive = r.Drive ?? "Unknown",
                DriveLabel = r.DriveLabel,
                ScanId = r.Id,
                ScannedAtUtc = r.CompletedAtUtc ?? r.StartedAtUtc,
                TotalBytes = r.DriveTotalBytes > 0 ? r.DriveTotalBytes : null,
                UsedBytes = r.DriveTotalBytes > 0 ? r.DriveUsedBytes : null,
                FreeBytes = r.DriveTotalBytes > 0 ? r.DriveFreeBytes : null,
                UsagePercent = r.DriveTotalBytes > 0 ? r.UsagePercent : null,
                FilesScanned = r.TotalFilesScanned,
                BytesScanned = r.TotalBytesScanned,
                CategoryStats = r.CategoryStats.ToList(),
                TopFolders = r.TopFolders.ToList()
            })
            .ToList();
    }

    private static CategoryBreakdownDto? BuildCategoryBreakdown(IReadOnlyList<ScanRecord> scans)
    {
        var latest = scans
            .Where(r => r.ScanType == "Drive" && r.Status == nameof(ScanStatus.Completed) && r.CategoryStats.Count > 0)
            .OrderByDescending(r => r.CompletedAtUtc ?? r.StartedAtUtc ?? r.CreatedAtUtc)
            .FirstOrDefault();

        if (latest is null) return null;
        return new CategoryBreakdownDto
        {
            SourceScanId = latest.Id,
            SourceScannedAtUtc = latest.CompletedAtUtc ?? latest.StartedAtUtc,
            Categories = latest.CategoryStats.OrderByDescending(c => c.Bytes).ToList()
        };
    }

    private async Task<ReportFindingSummaryDto?> BuildFindingSummaryAsync(
        IReadOnlyList<ScanRecord> scans,
        string scanType,
        CancellationToken cancellationToken)
    {
        var latest = scans
            .Where(r => r.ScanType == scanType && r.Status == nameof(ScanStatus.Completed))
            .OrderByDescending(r => r.CompletedAtUtc ?? r.StartedAtUtc ?? r.CreatedAtUtc)
            .FirstOrDefault();
        if (latest is null) return null;

        ScanFindingDocument? doc;
        try
        {
            doc = await _findings.GetByScanIdAsync(latest.Id, cancellationToken);
        }
        catch
        {
            doc = null;
        }

        return new ReportFindingSummaryDto
        {
            ScanId = latest.Id,
            ScanType = latest.ScanType,
            ScannedAtUtc = latest.CompletedAtUtc ?? latest.StartedAtUtc,
            ResultCount = doc?.TotalResultCount ?? latest.ResultCount,
            TotalFlaggedBytes = doc?.TotalFlaggedBytes ?? latest.TotalBytesFlagged,
            MinSizeBytes = latest.MinFileSizeBytes > 0 ? latest.MinFileSizeBytes : null,
            Truncated = doc?.Truncated ?? false,
            FindingsAvailable = doc is not null,
            Summary = doc?.Summary ?? latest.Summary,
            TopFiles = doc is null
                ? []
                : doc.Entries.OrderByDescending(e => e.SizeBytes).Take(MaxTopFiles).ToList()
        };
    }

    private async Task<ReportDuplicateSummaryDto?> BuildDuplicateSummaryAsync(
        IReadOnlyList<ScanRecord> scans,
        CancellationToken cancellationToken)
    {
        var latest = scans
            .Where(r => r.ScanType == "Duplicates" && r.Status == nameof(ScanStatus.Completed))
            .OrderByDescending(r => r.CompletedAtUtc ?? r.StartedAtUtc ?? r.CreatedAtUtc)
            .FirstOrDefault();
        if (latest is null) return null;

        ScanFindingDocument? doc;
        try
        {
            doc = await _findings.GetByScanIdAsync(latest.Id, cancellationToken);
        }
        catch
        {
            doc = null;
        }

        return new ReportDuplicateSummaryDto
        {
            ScanId = latest.Id,
            ScannedAtUtc = latest.CompletedAtUtc ?? latest.StartedAtUtc,
            GroupCount = doc?.DuplicateGroups.Count ?? 0,
            DuplicateFileCount = doc?.DuplicateGroups.Sum(g => g.Files.Count) ?? 0,
            RedundantBytes = doc?.DuplicateGroups.Sum(g => g.RedundantBytes) ?? 0,
            Truncated = doc?.Truncated ?? false,
            FindingsAvailable = doc is not null,
            Summary = doc?.Summary ?? latest.Summary
        };
    }

    private static HistoricalSummaryDto BuildHistoricalSummary(
        IReadOnlyList<ScanRecord> scans,
        IReadOnlyList<CleanupRecord> cleanups)
    {
        var timestamps = scans.Select(r => r.StartedAtUtc ?? r.CreatedAtUtc)
            .Concat(cleanups.Select(r => r.StartedAtUtc ?? r.CreatedAtUtc))
            .Where(d => d != default)
            .ToList();

        return new HistoricalSummaryDto
        {
            ScanCount = scans.Count,
            CleanupCount = cleanups.Count,
            ScansByType = scans.GroupBy(r => r.ScanType).ToDictionary(g => g.Key, g => g.Count()),
            ScansByStatus = scans.GroupBy(r => r.Status).ToDictionary(g => g.Key, g => g.Count()),
            CleanupsByStatus = cleanups.GroupBy(r => r.Status).ToDictionary(g => g.Key, g => g.Count()),
            OldestRecordUtc = timestamps.Count > 0 ? timestamps.Min() : null,
            NewestRecordUtc = timestamps.Count > 0 ? timestamps.Max() : null,
            HasHistory = scans.Count > 0 || cleanups.Count > 0
        };
    }

    private static IReadOnlyList<string> BuildNotes() =>
    [
        "Recycled file size is the total size of files verified moved to the Windows Recycle Bin; it is not the same as freed disk space.",
        "Recycle Bin files still occupy disk space until the bin is emptied, so free space may not increase immediately.",
        "Before/after free-space changes are shown only for cleanup operations with reliable readings and can be affected by unrelated disk activity.",
        "Analytics and report summaries use only persisted metadata and live drive capacity; unavailable values are marked as unavailable rather than estimated."
    ];

    private static string DateKey(DateTime utc) => utc.ToUniversalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
