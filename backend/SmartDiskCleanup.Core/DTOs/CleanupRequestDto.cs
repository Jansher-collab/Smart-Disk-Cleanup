namespace SmartDiskCleanup.Core.DTOs;

public class CleanupRequestDto
{
    public string? ScanId { get; set; }
    public List<CleanupItemRequest> Items { get; set; } = [];

    /// <summary>Must be true — cleanup never runs without explicit user confirmation.</summary>
    public bool Confirm { get; set; }

    /// <summary>Must be true — permanent deletion is never supported as a default or fallback.</summary>
    public bool UseRecycleBin { get; set; } = true;
}
