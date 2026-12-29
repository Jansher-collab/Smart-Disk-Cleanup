using SmartDiskCleanup.Core.DTOs;

namespace SmartDiskCleanup.Core.Interfaces;

public interface ITempFileScanService : IFindingScanService
{
    Task<ScanProgressDto> StartScanAsync(TempFileScanRequest? request = null, CancellationToken cancellationToken = default);
    IReadOnlyList<TempLocationDto> GetLocations();
}
