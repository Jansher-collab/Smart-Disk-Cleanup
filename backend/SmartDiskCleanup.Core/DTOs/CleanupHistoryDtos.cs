namespace SmartDiskCleanup.Core.DTOs;

public class CleanupHistoryItemDto
{
    public string CleanupId { get; set; } = string.Empty;
    public string? ScanId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? DriveName { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public long? DurationSeconds { get; set; }
    public int FilesRequested { get; set; }
    public int FilesProcessed { get; set; }
    public int FilesSucceeded { get; set; }
    public int FilesSkipped { get; set; }
    public int FilesFailed { get; set; }

    /// <summary>Sum of sizes of files verified moved to the Recycle Bin. Not actual freed disk space.</summary>
    public long BytesReclaimed { get; set; }

    /// <summary>Null when before/after capacity was not reliably recorded.</summary>
    public long? BytesBefore { get; set; }

    /// <summary>Null when before/after capacity was not reliably recorded.</summary>
    public long? BytesAfter { get; set; }

    /// <summary>BytesBefore - BytesAfter, only when both are reliable; may be negative due to other disk activity.</summary>
    public long? ObservedFreeSpaceChange { get; set; }

    public bool UsedRecycleBin { get; set; } = true;
    public bool IsPartial { get; set; }
    public int ErrorSampleCount { get; set; }
    public string? Summary { get; set; }
    public string? ErrorMessage { get; set; }
}

public class CleanupHistoryDetailDto
{
    public CleanupHistoryItemDto Item { get; set; } = new();
    public IReadOnlyList<string> ErrorSamples { get; set; } = [];
    public string? Notes { get; set; }
    public string? DataAvailabilityNote { get; set; }
}
