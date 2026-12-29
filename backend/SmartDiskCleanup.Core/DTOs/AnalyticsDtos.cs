namespace SmartDiskCleanup.Core.DTOs;

public class AnalyticsDto
{
    public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;
    public bool HasData { get; set; }
    public HistoricalSummaryDto HistoricalSummary { get; set; } = new();
    public IReadOnlyList<StorageTrendPointDto> StorageUsageTrend { get; set; } = [];
    public IReadOnlyList<DailyScanActivityDto> ScanActivity { get; set; } = [];
    public IReadOnlyList<DailyCleanupActivityDto> CleanupActivity { get; set; } = [];
    public IReadOnlyList<DailyBytesDto> RecycledSizeTrend { get; set; } = [];
    public IReadOnlyList<Models.StorageCategoryStat> CategoryDistribution { get; set; } = [];
    public IReadOnlyList<DriveComparisonDto> DriveComparison { get; set; } = [];
    public IReadOnlyList<string> Notes { get; set; } = [];
}

/// <summary>One completed drive analysis with recorded capacity; one point per drive per UTC day (latest).</summary>
public class StorageTrendPointDto
{
    public string Date { get; set; } = string.Empty;
    public string ScanId { get; set; } = string.Empty;
    public string Drive { get; set; } = string.Empty;
    public DateTime? ScannedAtUtc { get; set; }
    public long TotalBytes { get; set; }
    public long UsedBytes { get; set; }
    public long FreeBytes { get; set; }
    public double UsagePercent { get; set; }
}

public class DailyScanActivityDto
{
    public string Date { get; set; } = string.Empty;
    public int Total { get; set; }
    public IReadOnlyDictionary<string, int> ByType { get; set; } = new Dictionary<string, int>();
}

public class DailyCleanupActivityDto
{
    public string Date { get; set; } = string.Empty;
    public int Operations { get; set; }
    public int FilesSucceeded { get; set; }
    public int FilesSkipped { get; set; }
    public int FilesFailed { get; set; }
    public long BytesReclaimed { get; set; }
}

public class DailyBytesDto
{
    public string Date { get; set; } = string.Empty;
    public long BytesReclaimed { get; set; }
    public int Operations { get; set; }
}

public class DriveComparisonDto
{
    public string Name { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public long TotalBytes { get; set; }
    public long UsedBytes { get; set; }
    public long FreeBytes { get; set; }
    public double UsagePercent { get; set; }
    public bool IsReady { get; set; }
}
