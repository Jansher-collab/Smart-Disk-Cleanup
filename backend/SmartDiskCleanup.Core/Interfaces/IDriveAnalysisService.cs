using SmartDiskCleanup.Core.DTOs;

namespace SmartDiskCleanup.Core.Interfaces;

public interface IDriveAnalysisService
{
    Task<ScanProgressDto> StartScanAsync(string driveName, CancellationToken cancellationToken = default);
    Task<ScanProgressDto?> GetProgressAsync(string scanId, CancellationToken cancellationToken = default);
    bool TryCancel(string scanId);
}
