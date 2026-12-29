namespace SmartDiskCleanup.Core.DTOs;

public class TempFileScanRequest
{
    /// <summary>All | UserTemp | WindowsTemp</summary>
    public string Scope { get; set; } = "All";
}
