using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Models;
using SmartDiskCleanup.Infrastructure.Helpers;

namespace SmartDiskCleanup.Tests.UnitTests;

public class ReportExportWriterTests
{
    [Fact]
    public void FormatBytes_MatchesFrontendStyle()
    {
        Assert.Equal("0 B", ReportExportWriter.FormatBytes(0));
        Assert.Equal("1.0 KB", ReportExportWriter.FormatBytes(1024));
        Assert.Equal("100 MB", ReportExportWriter.FormatBytes(100L * 1024 * 1024));
        Assert.Equal("1.5 GB", ReportExportWriter.FormatBytes((long)(1.5 * 1024 * 1024 * 1024)));
    }

    [Fact]
    public void BuildCsv_ContainsKeySectionsAndValues()
    {
        var report = SampleReport();
        var bytes = ReportExportWriter.BuildCsv(report);
        var csv = System.Text.Encoding.UTF8.GetString(bytes);

        Assert.StartsWith("\uFEFFSmart Disk Cleanup - Storage Report", csv);
        Assert.Contains("Live Storage Summary", csv);
        Assert.Contains("Drive-wise Storage (Live Snapshot)", csv);
        Assert.Contains("Cleanup Summary (Recycle Bin Only)", csv);
        Assert.Contains("Recycled File Size (Bytes)", csv);
        Assert.Contains("2048", csv); // bytes reclaimed
        Assert.Contains("2.0 KB", csv); // formatted reclaimed
        Assert.Contains("Recycled file size is the size of files verified moved to the Recycle Bin", csv);
        Assert.Contains("Unavailable", csv); // missing before/after
    }

    [Fact]
    public void BuildPdf_ReturnsValidPdfHeaderAndFooter()
    {
        var report = SampleReport();
        var bytes = ReportExportWriter.BuildPdf(report);
        var text = System.Text.Encoding.ASCII.GetString(bytes);

        Assert.StartsWith("%PDF-1.4", text);
        Assert.Contains("%%EOF", text);
        Assert.Contains("/Type /Catalog", text);
        Assert.Contains("Smart Disk Cleanup - Storage Report", text);
        Assert.Contains("Recycled file size", text);
    }

    private static StorageReportDto SampleReport() => new()
    {
        GeneratedAtUtc = new DateTime(2026, 12, 27, 10, 0, 0, DateTimeKind.Utc),
        LiveStorage = new LiveStorageSnapshotDto
        {
            GeneratedAtUtc = new DateTime(2026, 12, 27, 10, 0, 0, DateTimeKind.Utc),
            TotalBytes = 1000,
            UsedBytes = 400,
            FreeBytes = 600,
            UsagePercent = 40,
            DriveCount = 1,
            ReadyDriveCount = 1,
            Drives =
            [
                new DriveInfoDto
                {
                    Name = "C:", Label = "System", RootPath = "C:\\", DriveType = "Fixed",
                    DriveFormat = "NTFS", IsReady = true, IsSystemDrive = true,
                    TotalBytes = 1000, UsedBytes = 400, FreeBytes = 600, UsagePercent = 40
                }
            ]
        },
        CategoryBreakdown = new CategoryBreakdownDto
        {
            SourceScanId = "scan1",
            SourceScannedAtUtc = new DateTime(2026, 12, 26, 10, 0, 0, DateTimeKind.Utc),
            Categories = [new StorageCategoryStat { Category = "Documents", Bytes = 100, Files = 2, Percent = 100 }]
        },
        CleanupSummary = new CleanupReportSummaryDto
        {
            OperationCount = 1,
            FilesSucceeded = 2,
            FilesSkipped = 0,
            FilesFailed = 0,
            BytesReclaimed = 2048,
            ReliableBeforeAfterCount = 0
        },
        CleanupOperations =
        [
            new CleanupReportOperationDto
            {
                CleanupId = "c1",
                Status = "Completed",
                DriveName = "C:",
                StartedAtUtc = new DateTime(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc),
                FilesSucceeded = 2,
                BytesReclaimed = 2048,
                BytesBefore = null,
                BytesAfter = null,
                ObservedFreeSpaceChange = null,
                Summary = "ok"
            }
        ],
        HistoricalSummary = new HistoricalSummaryDto
        {
            ScanCount = 1,
            CleanupCount = 1,
            HasHistory = true,
            ScansByType = new Dictionary<string, int> { ["Drive"] = 1 },
            ScansByStatus = new Dictionary<string, int> { ["Completed"] = 1 },
            CleanupsByStatus = new Dictionary<string, int> { ["Completed"] = 1 }
        },
        Notes = ["Note A"]
    };
}
