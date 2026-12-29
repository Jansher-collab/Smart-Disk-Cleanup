namespace SmartDiskCleanup.Core.DTOs;

public class StorageSummaryDto
{
    public long TotalBytes { get; set; }
    public long UsedBytes { get; set; }
    public long FreeBytes { get; set; }
    public double UsagePercent { get; set; }
    public int DriveCount { get; set; }
    public int ReadyDriveCount { get; set; }
    public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;
    public IReadOnlyList<DriveInfoDto> Drives { get; set; } = [];
}
