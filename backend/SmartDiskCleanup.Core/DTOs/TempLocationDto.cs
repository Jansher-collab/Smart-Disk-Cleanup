namespace SmartDiskCleanup.Core.DTOs;

public class TempLocationDto
{
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
}
