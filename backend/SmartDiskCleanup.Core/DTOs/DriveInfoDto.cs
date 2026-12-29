namespace SmartDiskCleanup.Core.DTOs;

public class DriveInfoDto
{
    public string Name { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string RootPath { get; set; } = string.Empty;
    public string DriveType { get; set; } = "Unknown";
    public string DriveFormat { get; set; } = "Unknown";
    public bool IsReady { get; set; }
    public bool IsSystemDrive { get; set; }
    public long TotalBytes { get; set; }
    public long UsedBytes { get; set; }
    public long FreeBytes { get; set; }
    public double UsagePercent { get; set; }
}
