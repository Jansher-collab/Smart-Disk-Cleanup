namespace SmartDiskCleanup.Core.Models;

/// <summary>
/// Stores metadata about a cleanup operation. Never stores actual file contents.
/// </summary>
public class CleanupRecord : BaseEntity
{
    public string? ScanId { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public int FilesRequested { get; set; }
    public int FilesProcessed { get; set; }
    public int FilesDeleted { get; set; }
    public int FilesSkipped { get; set; }
    public int FilesFailed { get; set; }
    public long BytesReclaimed { get; set; }
    public long BytesBefore { get; set; }
    public long BytesAfter { get; set; }
    public string? DriveName { get; set; }
    public bool UsedRecycleBin { get; set; } = true;
    public List<string> CleanupErrors { get; set; } = [];
    public string? Notes { get; set; }
    public string? Summary { get; set; }
    public string? ErrorMessage { get; set; }
}
