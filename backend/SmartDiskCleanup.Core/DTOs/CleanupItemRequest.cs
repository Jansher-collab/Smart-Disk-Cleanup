namespace SmartDiskCleanup.Core.DTOs;

/// <summary>
/// An explicitly selected file with the metadata captured at scan time for change detection.
/// </summary>
public class CleanupItemRequest
{
    public string Path { get; set; } = string.Empty;
    public long ExpectedSizeBytes { get; set; }
    public DateTime ExpectedModifiedAtUtc { get; set; }
}
