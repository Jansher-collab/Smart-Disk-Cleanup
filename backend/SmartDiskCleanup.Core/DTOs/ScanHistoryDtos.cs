using SmartDiskCleanup.Core.Models;

namespace SmartDiskCleanup.Core.DTOs;

public class ScanHistoryItemDto
{
    public string ScanId { get; set; } = string.Empty;
    public string ScanType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Drive { get; set; }
    public string? RootPath { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public long? DurationSeconds { get; set; }
    public int ResultCount { get; set; }
    public long TotalBytesFlagged { get; set; }
    public long TotalFilesScanned { get; set; }
    public long TotalBytesScanned { get; set; }
    public int ErrorCount { get; set; }
    public long? DriveTotalBytes { get; set; }
    public long? DriveUsedBytes { get; set; }
    public long? DriveFreeBytes { get; set; }
    public double? UsagePercent { get; set; }
    public bool IsPartial { get; set; }
    public string? Summary { get; set; }
    public string? ErrorMessage { get; set; }
}

public class ScanHistoryDetailDto
{
    public ScanHistoryItemDto Item { get; set; } = new();
    public ScanProgressDto Scan { get; set; } = new();
    public FindingsResultDto? Findings { get; set; }
    public string? DataAvailabilityNote { get; set; }
}
