using SmartDiskCleanup.Core.DTOs;

namespace SmartDiskCleanup.Core.Interfaces;

public interface IFindingScanService
{
    string ScanType { get; }
    Task<ScanProgressDto?> GetProgressAsync(string scanId, CancellationToken cancellationToken = default);
    Task<FindingsResultDto?> GetResultsAsync(string scanId, CancellationToken cancellationToken = default);
    bool TryCancel(string scanId);
}
