using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Exceptions;
using SmartDiskCleanup.Core.Interfaces;
using SmartDiskCleanup.Core.Models;

namespace SmartDiskCleanup.Infrastructure.Services;

/// <summary>
/// MongoDB-backed application settings with first-time defaults and strict validation.
/// Safety guarantees (confirmation, Recycle Bin only, protected paths) cannot be disabled.
/// </summary>
public sealed class SettingsService : ISettingsService
{
    private const string DefaultKey = "default";
    private const long MinSizeBytes = 1024;
    private const long MaxSizeBytes = 100L * 1024 * 1024 * 1024 * 4;
    private static readonly Regex DriveNamePattern = new(@"^[A-Za-z]:?$", RegexOptions.Compiled);

    private readonly IRepository<AppSettingsDocument> _repository;
    private readonly ILogger<SettingsService> _logger;

    public SettingsService(IRepository<AppSettingsDocument> repository, ILogger<SettingsService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<AppSettingsDto> GetAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var doc = await _repository.GetByIdAsync(DefaultKey, cancellationToken);
            return doc is null
                ? new AppSettingsDto()
                : AppSettingsDto.FromDocument(doc);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Could not read persistent settings from MongoDB; returning defaults.");
            return new AppSettingsDto();
        }
    }

    public async Task<AppSettingsDto> UpdateAsync(
        AppSettingsDto request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
            throw new ValidationException("Settings payload is required.");

        if (!request.ConfirmBeforeCleanup || !request.SendToRecycleBin || !request.ProtectSystemFiles)
        {
            throw new ValidationException(
                "Confirmation, Recycle Bin-only cleanup, and protected path enforcement are mandatory safety guarantees and cannot be disabled.");
        }

        if (request.LargeFileThresholdBytes < MinSizeBytes || request.LargeFileThresholdBytes > MaxSizeBytes)
            throw new ValidationException($"Large file threshold must be between 1 KB and 4 GB.");

        if (request.DuplicateMinSizeBytes < MinSizeBytes || request.DuplicateMinSizeBytes > MaxSizeBytes)
            throw new ValidationException($"Duplicate minimum size must be between 1 KB and 4 GB.");

        var scope = request.DefaultTempScanScope?.Trim() ?? "All";
        if (scope is not ("All" or "UserTemp" or "WindowsTemp"))
            throw new ValidationException("Default temp scan scope must be All, UserTemp, or WindowsTemp.");

        string? driveName = null;
        if (!string.IsNullOrWhiteSpace(request.DefaultDriveName))
        {
            var candidate = request.DefaultDriveName.Trim().Replace("/", "\\");
            if (!DriveNamePattern.IsMatch(candidate))
                throw new ValidationException("Default drive must be a Windows drive letter such as 'C:'.");
            driveName = char.ToUpperInvariant(candidate[0]) + ":";
        }

        var refresh = request.DashboardRefreshSeconds;
        if (refresh != 0 && (refresh < 15 || refresh > 300))
            throw new ValidationException("Dashboard refresh must be 0 (manual) or between 15 and 300 seconds.");

        var pageSize = Math.Clamp(request.DefaultHistoryPageSize, 5, 50);
        var format = request.DefaultReportFormat?.Trim().ToLowerInvariant();
        if (format is not ("csv" or "pdf"))
            throw new ValidationException("Default report format must be csv or pdf.");

        var now = DateTime.UtcNow;
        var doc = new AppSettingsDocument
        {
            Id = DefaultKey,
            Key = DefaultKey,
            ConfirmBeforeCleanup = true,
            SendToRecycleBin = true,
            ProtectSystemFiles = true,
            RequireExplicitAcknowledgement = request.RequireExplicitAcknowledgement,
            ShowCleanupWarnings = request.ShowCleanupWarnings,
            LargeFileThresholdBytes = request.LargeFileThresholdBytes,
            DuplicateMinSizeBytes = request.DuplicateMinSizeBytes,
            DefaultTempScanScope = scope,
            DefaultDriveName = driveName,
            DashboardRefreshSeconds = refresh,
            ShowCategoryChart = request.ShowCategoryChart,
            ShowRecentScans = request.ShowRecentScans,
            DefaultReportFormat = format,
            DefaultHistoryPageSize = pageSize,
            IncludeErrorSamplesInReports = request.IncludeErrorSamplesInReports,
            EnableAnimations = request.EnableAnimations,
            ReducedMotion = request.ReducedMotion,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        try
        {
            var existing = await _repository.GetByIdAsync(DefaultKey, cancellationToken);
            if (existing is null)
            {
                await _repository.InsertAsync(doc, cancellationToken);
            }
            else
            {
                doc.CreatedAtUtc = existing.CreatedAtUtc;
                await _repository.ReplaceAsync(doc, cancellationToken);
            }
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Could not persist application settings to MongoDB.");
            throw new FileOperationException("Settings could not be saved to local MongoDB.", inner: ex);
        }

        return AppSettingsDto.FromDocument(doc);
    }
}
