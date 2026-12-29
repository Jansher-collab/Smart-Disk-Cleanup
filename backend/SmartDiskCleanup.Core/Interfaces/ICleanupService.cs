using SmartDiskCleanup.Core.DTOs;

namespace SmartDiskCleanup.Core.Interfaces;

public interface ICleanupService
{
    Task<IReadOnlyList<CleanupCandidateDto>> GetCandidatesAsync(
        string? scanId = null,
        CancellationToken cancellationToken = default);

    Task<CleanupValidationDto> ValidateAsync(
        CleanupRequestDto request,
        CancellationToken cancellationToken = default);

    Task<CleanupProgressDto> StartCleanupAsync(
        CleanupRequestDto request,
        CancellationToken cancellationToken = default);

    Task<CleanupProgressDto?> GetProgressAsync(
        string cleanupId,
        CancellationToken cancellationToken = default);

    bool TryCancel(string cleanupId);

    Task<CleanupResultDto?> GetResultAsync(
        string cleanupId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CleanupProgressDto>> GetHistoryAsync(
        int limit = 20,
        CancellationToken cancellationToken = default);
}
