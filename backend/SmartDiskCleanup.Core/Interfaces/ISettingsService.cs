using SmartDiskCleanup.Core.DTOs;

namespace SmartDiskCleanup.Core.Interfaces;

public interface ISettingsService
{
    Task<AppSettingsDto> GetAsync(CancellationToken cancellationToken = default);
    Task<AppSettingsDto> UpdateAsync(AppSettingsDto request, CancellationToken cancellationToken = default);
}
