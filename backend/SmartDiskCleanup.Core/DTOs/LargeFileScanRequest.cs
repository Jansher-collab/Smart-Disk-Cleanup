namespace SmartDiskCleanup.Core.DTOs;

public class LargeFileScanRequest
{
    public string DriveName { get; set; } = string.Empty;
    /// <summary>When omitted, the persisted default large-file threshold from settings is used.</summary>
    public long? MinSizeBytes { get; set; }
}
