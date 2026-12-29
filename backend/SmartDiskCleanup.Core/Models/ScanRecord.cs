namespace SmartDiskCleanup.Core.Models;

/// <summary>
/// Stores metadata about a scan run. Never stores actual file contents.
/// </summary>
public class ScanRecord : BaseEntity
{
    /// <summary>Drive | LargeFiles | TempFiles | Duplicates</summary>
    public string ScanType { get; set; } = "Drive";
    public long MinFileSizeBytes { get; set; }
    public int ResultCount { get; set; }
    public string? Drive { get; set; }
    public string? RootPath { get; set; }
    public string? DriveLabel { get; set; }
    public string? DriveType { get; set; }
    public string? DriveFormat { get; set; }
    public long DriveTotalBytes { get; set; }
    public long DriveUsedBytes { get; set; }
    public long DriveFreeBytes { get; set; }
    public double UsagePercent { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public long TotalFilesScanned { get; set; }
    public long DirectoriesScanned { get; set; }
    public long TotalBytesScanned { get; set; }
    public long TotalBytesFlagged { get; set; }
    public int ErrorCount { get; set; }
    public List<string> ScanErrors { get; set; } = [];
    public List<StorageCategoryStat> CategoryStats { get; set; } = [];
    public List<FolderUsageStat> TopFolders { get; set; } = [];
    public string? Summary { get; set; }
    public string? ErrorMessage { get; set; }
}
