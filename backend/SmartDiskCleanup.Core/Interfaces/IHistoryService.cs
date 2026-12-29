using SmartDiskCleanup.Core.DTOs;

namespace SmartDiskCleanup.Core.Interfaces;

public interface IHistoryService
{
    Task<PagedResultDto<ScanHistoryItemDto>> GetScanHistoryAsync(
        string? search = null,
        string? scanType = null,
        string? status = null,
        string sortBy = "date",
        string sortDirection = "desc",
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);

    Task<ScanHistoryDetailDto?> GetScanDetailAsync(
        string scanId,
        CancellationToken cancellationToken = default);

    Task<PagedResultDto<CleanupHistoryItemDto>> GetCleanupHistoryAsync(
        string? search = null,
        string? status = null,
        string sortBy = "date",
        string sortDirection = "desc",
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);

    Task<CleanupHistoryDetailDto?> GetCleanupDetailAsync(
        string cleanupId,
        CancellationToken cancellationToken = default);
}
