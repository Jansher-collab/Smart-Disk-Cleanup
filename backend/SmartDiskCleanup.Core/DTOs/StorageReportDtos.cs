using SmartDiskCleanup.Core.Models;

namespace SmartDiskCleanup.Core.DTOs;

public class StorageReportDto
{
    public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Null when live drive capacity is unavailable; never fabricated.</summary>
    public LiveStorageSnapshotDto? LiveStorage { get; set; }

    public IReadOnlyList<DriveReportDto> DriveReports { get; set; } = [];
    public CategoryBreakdownDto? CategoryBreakdown { get; set; }
    public ReportFindingSummaryDto? LargeFilesSummary { get; set; }
    public ReportFindingSummaryDto? TempFilesSummary { get; set; }
    public ReportDuplicateSummaryDto? DuplicatesSummary { get; set; }
    public CleanupReportSummaryDto CleanupSummary { get; set; } = new();
    public IReadOnlyList<CleanupReportOperationDto> CleanupOperations { get; set; } = [];
    public HistoricalSummaryDto HistoricalSummary { get; set; } = new();
    public IReadOnlyList<string> Notes { get; set; } = [];
}

public class LiveStorageSnapshotDto
{
    public DateTime GeneratedAtUtc { get; set; }
    public long TotalBytes { get; set; }
    public long UsedBytes { get; set; }
    public long FreeBytes { get; set; }
    public double UsagePercent { get; set; }
    public int DriveCount { get; set; }
    public int ReadyDriveCount { get; set; }
    public IReadOnlyList<DriveInfoDto> Drives { get; set; } = [];
}

public class DriveReportDto
{
    public string Drive { get; set; } = string.Empty;
    public string? DriveLabel { get; set; }
    public string ScanId { get; set; } = string.Empty;
    public DateTime? ScannedAtUtc { get; set; }
    public long? TotalBytes { get; set; }
    public long? UsedBytes { get; set; }
    public long? FreeBytes { get; set; }
    public double? UsagePercent { get; set; }
    public long FilesScanned { get; set; }
    public long BytesScanned { get; set; }
    public IReadOnlyList<StorageCategoryStat> CategoryStats { get; set; } = [];
    public IReadOnlyList<FolderUsageStat> TopFolders { get; set; } = [];
}

public class CategoryBreakdownDto
{
    public string SourceScanId { get; set; } = string.Empty;
    public DateTime? SourceScannedAtUtc { get; set; }
    public IReadOnlyList<StorageCategoryStat> Categories { get; set; } = [];
}

public class ReportFindingSummaryDto
{
    public string ScanId { get; set; } = string.Empty;
    public string ScanType { get; set; } = string.Empty;
    public DateTime? ScannedAtUtc { get; set; }
    public int ResultCount { get; set; }
    public long TotalFlaggedBytes { get; set; }
    public long? MinSizeBytes { get; set; }
    public bool Truncated { get; set; }
    public bool FindingsAvailable { get; set; }
    public string? Summary { get; set; }
    public IReadOnlyList<FileFindingDto> TopFiles { get; set; } = [];
}

public class ReportDuplicateSummaryDto
{
    public string ScanId { get; set; } = string.Empty;
    public DateTime? ScannedAtUtc { get; set; }
    public int GroupCount { get; set; }
    public int DuplicateFileCount { get; set; }
    public long RedundantBytes { get; set; }
    public bool Truncated { get; set; }
    public bool FindingsAvailable { get; set; }
    public string? Summary { get; set; }
}

public class CleanupReportSummaryDto
{
    public int OperationCount { get; set; }
    public int FilesSucceeded { get; set; }
    public int FilesSkipped { get; set; }
    public int FilesFailed { get; set; }

    /// <summary>Size of files verified moved to the Recycle Bin, NOT actual freed disk space.</summary>
    public long BytesReclaimed { get; set; }

    /// <summary>Count of operations with reliable before/after free-space readings.</summary>
    public int ReliableBeforeAfterCount { get; set; }
}

public class CleanupReportOperationDto
{
    public string CleanupId { get; set; } = string.Empty;
    public string? ScanId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? DriveName { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public int FilesSucceeded { get; set; }
    public int FilesSkipped { get; set; }
    public int FilesFailed { get; set; }
    public long BytesReclaimed { get; set; }
    public long? BytesBefore { get; set; }
    public long? BytesAfter { get; set; }
    public long? ObservedFreeSpaceChange { get; set; }
    public IReadOnlyList<string> ErrorSamples { get; set; } = [];
    public string? Summary { get; set; }
}

public class HistoricalSummaryDto
{
    public int ScanCount { get; set; }
    public int CleanupCount { get; set; }
    public IReadOnlyDictionary<string, int> ScansByType { get; set; } = new Dictionary<string, int>();
    public IReadOnlyDictionary<string, int> ScansByStatus { get; set; } = new Dictionary<string, int>();
    public IReadOnlyDictionary<string, int> CleanupsByStatus { get; set; } = new Dictionary<string, int>();
    public DateTime? OldestRecordUtc { get; set; }
    public DateTime? NewestRecordUtc { get; set; }
    public bool HasHistory { get; set; }
}

public class ExportFileDto
{
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public byte[] Content { get; set; } = [];
}
