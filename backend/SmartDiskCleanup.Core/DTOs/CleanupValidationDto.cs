namespace SmartDiskCleanup.Core.DTOs;

public class CleanupValidationDto
{
    public int ValidCount { get; set; }
    public int InvalidCount { get; set; }
    public IReadOnlyList<CleanupCandidateDto> Items { get; set; } = [];
}
