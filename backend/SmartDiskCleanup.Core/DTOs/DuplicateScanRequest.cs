namespace SmartDiskCleanup.Core.DTOs;

public class DuplicateScanRequest
{
    public string DriveName { get; set; } = string.Empty;
    public long MinSizeBytes { get; set; } = 1024L * 1024;
    public long MaxFileSizeBytes { get; set; } = 512L * 1024 * 1024;
}
