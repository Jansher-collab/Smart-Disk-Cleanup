using SmartDiskCleanup.Core.DTOs;

namespace SmartDiskCleanup.Core.Interfaces;

public interface IReportService
{
    Task<StorageReportDto> BuildStorageReportAsync(CancellationToken cancellationToken = default);
    Task<AnalyticsDto> BuildAnalyticsAsync(CancellationToken cancellationToken = default);
    Task<ExportFileDto> ExportReportAsync(string format, CancellationToken cancellationToken = default);
}
