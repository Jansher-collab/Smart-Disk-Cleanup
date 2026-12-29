namespace SmartDiskCleanup.Core.Models;

/// <summary>
/// Capped finding metadata for one Phase 3 scan. Stored in its own collection to keep
/// scan history lightweight. Never stores actual file contents.
/// </summary>
public class ScanFindingDocument : BaseEntity
{
    public string ScanId { get; set; } = string.Empty;
    public string ScanType { get; set; } = string.Empty;
    public long TotalFlaggedBytes { get; set; }
    public int TotalResultCount { get; set; }
    public bool Truncated { get; set; }
    public string? Summary { get; set; }
    public List<DTOs.FileFindingDto> Entries { get; set; } = [];
    public List<DTOs.DuplicateGroupDto> DuplicateGroups { get; set; } = [];
    public List<StorageCategoryStat> CategoryStats { get; set; } = [];
}
