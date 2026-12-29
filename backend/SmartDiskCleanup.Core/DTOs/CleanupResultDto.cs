namespace SmartDiskCleanup.Core.DTOs;

/// <summary>
/// Final summary of a cleanup operation. Only files verified as moved to the Recycle Bin
/// are counted in FilesSucceeded / BytesReclaimed.
/// </summary>
public class CleanupResultDto
{
    public string CleanupId { get; set; } = string.Empty;
    public string? ScanId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? DriveName { get; set; }
    public int FilesRequested { get; set; }
    public int FilesSucceeded { get; set; }
    public int FilesSkipped { get; set; }
    public int FilesFailed { get; set; }
    public long BytesReclaimed { get; set; }
    public long BytesBefore { get; set; }
    public long BytesAfter { get; set; }
    public bool UsedRecycleBin { get; set; } = true;
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public string? Summary { get; set; }
    public string? ErrorMessage { get; set; }
    public IReadOnlyList<string> Errors { get; set; } = [];
}
