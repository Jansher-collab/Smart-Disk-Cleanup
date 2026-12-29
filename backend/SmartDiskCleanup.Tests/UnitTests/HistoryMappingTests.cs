using SmartDiskCleanup.Core.Models;
using SmartDiskCleanup.Infrastructure.Helpers;

namespace SmartDiskCleanup.Tests.UnitTests;

public class HistoryMappingTests
{
    [Fact]
    public void ToScanItem_ComputesDurationAndNullsUnknownCapacity()
    {
        var record = new ScanRecord
        {
            Id = "s1",
            ScanType = "Drive",
            Status = "Completed",
            StartedAtUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            CompletedAtUtc = new DateTime(2026, 1, 1, 0, 1, 30, DateTimeKind.Utc),
            DriveTotalBytes = 0, // unknown
            DriveUsedBytes = 0,
            DriveFreeBytes = 0,
            UsagePercent = 0,
        };

        var item = HistoryMapping.ToItem(record);

        Assert.Equal(90, item.DurationSeconds);
        Assert.Null(item.DriveTotalBytes);
        Assert.Null(item.DriveUsedBytes);
        Assert.Null(item.DriveFreeBytes);
        Assert.Null(item.UsagePercent);
        Assert.False(item.IsPartial);
    }

    [Fact]
    public void ToCleanupItem_DistinguishesReclaimedSizeFromObservedChange()
    {
        var record = new CleanupRecord
        {
            Id = "c1",
            Status = "Completed",
            StartedAtUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            CompletedAtUtc = new DateTime(2026, 1, 1, 0, 0, 10, DateTimeKind.Utc),
            FilesDeleted = 2,
            FilesSkipped = 1,
            FilesFailed = 0,
            BytesReclaimed = 5000,
            BytesBefore = 10000,
            BytesAfter = 9000,
            CleanupErrors = ["err1"]
        };

        var item = HistoryMapping.ToItem(record);

        Assert.Equal(5000, item.BytesReclaimed);
        Assert.Equal(10000, item.BytesBefore);
        Assert.Equal(9000, item.BytesAfter);
        Assert.Equal(1000, item.ObservedFreeSpaceChange); // before - after
        Assert.Equal(1, item.ErrorSampleCount);
        Assert.Equal(10, item.DurationSeconds);
    }

    [Fact]
    public void ToCleanupItem_NullsObservedChangeWhenBeforeAfterMissing()
    {
        var record = new CleanupRecord
        {
            Id = "c2",
            Status = "Failed",
            BytesReclaimed = 123,
            BytesBefore = 0,
            BytesAfter = 0
        };

        var item = HistoryMapping.ToItem(record);

        Assert.Equal(123, item.BytesReclaimed);
        Assert.Null(item.BytesBefore);
        Assert.Null(item.BytesAfter);
        Assert.Null(item.ObservedFreeSpaceChange);
    }
}
