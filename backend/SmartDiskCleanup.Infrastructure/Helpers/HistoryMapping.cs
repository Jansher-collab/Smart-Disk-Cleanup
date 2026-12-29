using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Enums;
using SmartDiskCleanup.Core.Models;

namespace SmartDiskCleanup.Infrastructure.Helpers;

/// <summary>
/// Shared mapping for scan and cleanup history. Never fabricates capacity or duration values.
/// </summary>
public static class HistoryMapping
{
    public static long? ComputeDurationSeconds(DateTime? start, DateTime? end)
    {
        if (start is null || end is null || end.Value < start.Value) return null;
        return (long)Math.Round((end.Value - start.Value).TotalSeconds);
    }

    public static ScanHistoryItemDto ToItem(ScanRecord r) => new()
    {
        ScanId = r.Id,
        ScanType = r.ScanType,
        Status = r.Status,
        Drive = r.Drive,
        RootPath = r.RootPath,
        StartedAtUtc = r.StartedAtUtc,
        CompletedAtUtc = r.CompletedAtUtc,
        DurationSeconds = ComputeDurationSeconds(r.StartedAtUtc, r.CompletedAtUtc),
        ResultCount = r.ResultCount,
        TotalBytesFlagged = r.TotalBytesFlagged,
        TotalFilesScanned = r.TotalFilesScanned,
        TotalBytesScanned = r.TotalBytesScanned,
        ErrorCount = r.ErrorCount,
        DriveTotalBytes = r.DriveTotalBytes > 0 ? r.DriveTotalBytes : null,
        DriveUsedBytes = r.DriveTotalBytes > 0 ? r.DriveUsedBytes : null,
        DriveFreeBytes = r.DriveTotalBytes > 0 ? r.DriveFreeBytes : null,
        UsagePercent = r.DriveTotalBytes > 0 ? r.UsagePercent : null,
        IsPartial = r.Status is not nameof(ScanStatus.Completed) || r.CompletedAtUtc is null,
        Summary = r.Summary,
        ErrorMessage = r.ErrorMessage
    };

    public static CleanupHistoryItemDto ToItem(CleanupRecord r)
    {
        long? before = r.BytesBefore > 0 ? r.BytesBefore : null;
        long? after = r.BytesAfter > 0 ? r.BytesAfter : null;
        return new CleanupHistoryItemDto
        {
            CleanupId = r.Id,
            ScanId = r.ScanId,
            Status = r.Status,
            DriveName = r.DriveName,
            StartedAtUtc = r.StartedAtUtc,
            CompletedAtUtc = r.CompletedAtUtc,
            DurationSeconds = ComputeDurationSeconds(r.StartedAtUtc, r.CompletedAtUtc),
            FilesRequested = r.FilesRequested,
            FilesProcessed = r.FilesProcessed,
            FilesSucceeded = r.FilesDeleted,
            FilesSkipped = r.FilesSkipped,
            FilesFailed = r.FilesFailed,
            BytesReclaimed = r.BytesReclaimed,
            BytesBefore = before,
            BytesAfter = after,
            ObservedFreeSpaceChange = before is not null && after is not null ? before.Value - after.Value : null,
            UsedRecycleBin = r.UsedRecycleBin,
            IsPartial = r.Status is not (nameof(CleanupStatus.Completed) or nameof(CleanupStatus.Failed))
                        || r.CompletedAtUtc is null,
            ErrorSampleCount = r.CleanupErrors.Count,
            Summary = r.Summary ?? r.Notes,
            ErrorMessage = r.ErrorMessage
        };
    }
}
