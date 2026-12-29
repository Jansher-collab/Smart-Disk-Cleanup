namespace SmartDiskCleanup.Core.DTOs;

public class DuplicateGroupDto
{
    public string HashSha256 { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public long TotalBytes { get; set; }
    public long RedundantBytes { get; set; }
    public IReadOnlyList<FileFindingDto> Files { get; set; } = [];
}
