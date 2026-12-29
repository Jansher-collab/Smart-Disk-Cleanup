using SmartDiskCleanup.Core.Models;

namespace SmartDiskCleanup.Core.DTOs;

public class ScanProgressDto
{
    public string ScanId { get; set; } = string.Empty;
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
    public int ErrorCount { get; set; }
    public IReadOnlyList<string> ScanErrors { get; set; } = [];
    public IReadOnlyList<StorageCategoryStat> CategoryStats { get; set; } = [];
    public IReadOnlyList<FolderUsageStat> TopFolders { get; set; } = [];
    public string? Summary { get; set; }
    public string? ErrorMessage { get; set; }

    public static ScanProgressDto FromRecord(ScanRecord r) => new()
    {
        ScanId = r.Id,
        ScanType = r.ScanType,
        MinFileSizeBytes = r.MinFileSizeBytes,
        ResultCount = r.ResultCount,
        Drive = r.Drive,
        RootPath = r.RootPath,
        DriveLabel = r.DriveLabel,
        DriveType = r.DriveType,
        DriveFormat = r.DriveFormat,
        DriveTotalBytes = r.DriveTotalBytes,
        DriveUsedBytes = r.DriveUsedBytes,
        DriveFreeBytes = r.DriveFreeBytes,
        UsagePercent = r.UsagePercent,
        Status = r.Status,
        StartedAtUtc = r.StartedAtUtc,
        CompletedAtUtc = r.CompletedAtUtc,
        TotalFilesScanned = r.TotalFilesScanned,
        DirectoriesScanned = r.DirectoriesScanned,
        TotalBytesScanned = r.TotalBytesScanned,
        ErrorCount = r.ErrorCount,
        ScanErrors = r.ScanErrors.ToList(),
        CategoryStats = r.CategoryStats.ToList(),
        TopFolders = r.TopFolders.ToList(),
        Summary = r.Summary,
        ErrorMessage = r.ErrorMessage
    };
}
