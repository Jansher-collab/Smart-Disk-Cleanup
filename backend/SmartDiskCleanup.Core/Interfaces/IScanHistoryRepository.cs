using SmartDiskCleanup.Core.Models;

namespace SmartDiskCleanup.Core.Interfaces;

public interface IScanHistoryRepository : IRepository<ScanRecord>
{
    Task<IReadOnlyList<ScanRecord>> GetRecentAsync(int limit, CancellationToken cancellationToken = default);
}
