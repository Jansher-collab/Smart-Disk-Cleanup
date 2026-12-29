namespace SmartDiskCleanup.Core.Interfaces;

/// <summary>
/// Windows Recycle Bin integration. Implementations must never fall back to permanent deletion.
/// </summary>
public interface IRecycleBinService
{
    bool TrySendToRecycleBin(string path, out string? error);
}
