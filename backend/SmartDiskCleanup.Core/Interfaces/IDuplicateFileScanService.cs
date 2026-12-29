using SmartDiskCleanup.Core.DTOs;

namespace SmartDiskCleanup.Core.Interfaces;

public interface IDuplicateFileScanService : IFindingScanService
{
    Task<ScanProgressDto> StartScanAsync(DuplicateScanRequest request, CancellationToken cancellationToken = default);
}
