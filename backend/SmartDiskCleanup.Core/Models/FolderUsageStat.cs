namespace SmartDiskCleanup.Core.Models;

public class FolderUsageStat
{
    public string Path { get; set; } = string.Empty;
    public long Bytes { get; set; }
    public long Files { get; set; }
    public int Skipped { get; set; }
}
