using SmartDiskCleanup.Core.DTOs;

namespace SmartDiskCleanup.Core.Interfaces;

public interface ILargeFileScanService : IFindingScanService
{
    Task<ScanProgressDto> StartScanAsync(LargeFileScanRequest request, CancellationToken cancellationToken = default);
}
