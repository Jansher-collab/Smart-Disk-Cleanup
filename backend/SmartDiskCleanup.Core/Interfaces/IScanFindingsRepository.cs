using SmartDiskCleanup.Core.Models;

namespace SmartDiskCleanup.Core.Interfaces;

public interface IScanFindingsRepository
{
    Task<ScanFindingDocument?> GetByScanIdAsync(string scanId, CancellationToken cancellationToken = default);
    Task SaveAsync(ScanFindingDocument document, CancellationToken cancellationToken = default);
}
