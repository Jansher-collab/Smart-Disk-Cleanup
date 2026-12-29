namespace SmartDiskCleanup.Core.DTOs;

/// <summary>
/// Metadata about a single file finding. Never includes file contents.
/// </summary>
public class FileFindingDto
{
    public string Path { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Extension { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime ModifiedAtUtc { get; set; }
    public string Category { get; set; } = "Other";
    public string? Location { get; set; }
    public string? HashSha256 { get; set; }
}
