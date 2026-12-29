namespace SmartDiskCleanup.Core.DTOs;

/// <summary>
/// A discovered file from prior scan findings with a live eligibility assessment.
/// Only Eligible candidates may be selected for cleanup.
/// </summary>
public class CleanupCandidateDto
{
    public string Path { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Extension { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime ModifiedAtUtc { get; set; }
    public string Category { get; set; } = string.Empty;
    public string? Location { get; set; }
    public string? ScanId { get; set; }
    public string? ScanType { get; set; }
    public string Eligibility { get; set; } = string.Empty;
    public string? Reason { get; set; }
}
