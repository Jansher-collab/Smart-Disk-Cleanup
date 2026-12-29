namespace SmartDiskCleanup.Core.DTOs;

public class FindingsResultDto
{
    public string ScanId { get; set; } = string.Empty;
    public string ScanType { get; set; } = string.Empty;
    public long TotalFlaggedBytes { get; set; }
    public int TotalResultCount { get; set; }
    public bool Truncated { get; set; }
    public string? Summary { get; set; }
    public IReadOnlyList<FileFindingDto> Entries { get; set; } = [];
    public IReadOnlyList<DuplicateGroupDto> DuplicateGroups { get; set; } = [];
    public IReadOnlyList<Models.StorageCategoryStat> CategoryStats { get; set; } = [];
}
