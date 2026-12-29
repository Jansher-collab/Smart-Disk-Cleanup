namespace SmartDiskCleanup.Core.Models;

public class StorageCategoryStat
{
    public string Category { get; set; } = "Other";
    public long Bytes { get; set; }
    public long Files { get; set; }
    public double Percent { get; set; }
}
