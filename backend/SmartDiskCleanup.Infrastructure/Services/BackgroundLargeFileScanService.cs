using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Exceptions;
using SmartDiskCleanup.Core.Interfaces;
using SmartDiskCleanup.Core.Models;
using SmartDiskCleanup.Infrastructure.Helpers;

namespace SmartDiskCleanup.Infrastructure.Services;

public class BackgroundLargeFileScanService : FindingScanServiceBase, ILargeFileScanService
{
    private const int MaxEntries = 500;
    private const long MinAllowedBytes = 1024;
    private const long MaxAllowedBytes = 100L * 1024 * 1024 * 1024;

    private readonly IDriveInfoService _driveInfo;
    private readonly ISettingsService _settings;

    public BackgroundLargeFileScanService(
        IDriveInfoService driveInfo,
        ISettingsService settings,
        IFileSystemService fileSystem,
        IScanHistoryRepository history,
        IScanFindingsRepository findings,
        ILogger<BackgroundLargeFileScanService> logger,
        IHostApplicationLifetime lifetime)
        : base(fileSystem, history, findings, logger, lifetime)
    {
        _driveInfo = driveInfo;
        _settings = settings;
    }

    public override string ScanType => "LargeFiles";

    public async Task<ScanProgressDto> StartScanAsync(
        LargeFileScanRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalized = DriveNameParser.Normalize(request.DriveName);
        var drive = _driveInfo.GetDrives()
            .FirstOrDefault(d => string.Equals(d.Name, normalized, StringComparison.OrdinalIgnoreCase));

        if (drive is null)
            throw new ValidationException($"Drive '{normalized}' was not found on this system.");
        if (!drive.IsReady)
            throw new ValidationException($"Drive '{normalized}' is not ready or is inaccessible.");

        var defaultThreshold = (await _settings.GetAsync(cancellationToken)).LargeFileThresholdBytes;
        var minSizeBytes = Math.Clamp(
            request.MinSizeBytes ?? defaultThreshold, MinAllowedBytes, MaxAllowedBytes);
        var record = new ScanRecord
        {
            Drive = drive.Name,
            RootPath = drive.RootPath,
            DriveLabel = drive.Label,
            DriveType = drive.DriveType,
            DriveFormat = drive.DriveFormat,
            DriveTotalBytes = drive.TotalBytes,
            DriveUsedBytes = drive.UsedBytes,
            DriveFreeBytes = drive.FreeBytes,
            UsagePercent = drive.UsagePercent,
            MinFileSizeBytes = minSizeBytes
        };

        return await StartScanCoreAsync(
            record,
            job => Task.FromResult(RunScan(job, drive.RootPath, minSizeBytes)),
            cancellationToken);
    }

    private FindingsResultDto RunScan(FindingJob job, string root, long minSizeBytes)
    {
        var ct = job.Cts.Token;
        var heap = new PriorityQueue<FileFindingDto, long>();
        var categoryStats = new Dictionary<string, (long Bytes, long Files)>(StringComparer.OrdinalIgnoreCase);
        long totalMatches = 0;
        long totalFlaggedBytes = 0;

        FindingsResultDto BuildResult() => new()
        {
            ScanId = job.Record.Id,
            ScanType = ScanType,
            TotalResultCount = (int)Math.Min(int.MaxValue, totalMatches),
            TotalFlaggedBytes = totalFlaggedBytes,
            Truncated = totalMatches > MaxEntries,
            Entries = heap.UnorderedItems.Select(x => x.Element).OrderByDescending(e => e.SizeBytes).Take(MaxEntries).ToList(),
            CategoryStats = categoryStats
                .Select(kv => new StorageCategoryStat
                {
                    Category = kv.Key,
                    Bytes = kv.Value.Bytes,
                    Files = kv.Value.Files,
                    Percent = totalFlaggedBytes > 0 ? Math.Round(kv.Value.Bytes * 100d / totalFlaggedBytes, 1) : 0
                })
                .OrderByDescending(c => c.Bytes)
                .ToList(),
            Summary = $"Found {totalMatches:N0} files at or above {minSizeBytes / (1024d * 1024d):0.#} MB."
        };

        try
        {
            foreach (var filePath in SafeDirectoryTraversal.EnumerateFiles(
                root, FileSystem, ct,
                onError: (path, ex) => RecordError(job, path, ex),
                onDirectoryVisited: () => IncrementDirectories(job)))
            {
                ct.ThrowIfCancellationRequested();
                if (!FileMetadataReader.TryRead(filePath, out var info, out var error))
                {
                    if (error is not null) RecordError(job, filePath, error);
                    continue;
                }

                var size = Math.Max(0, info!.Length);
                IncrementScanned(job, size);
                if (size < minSizeBytes) continue;

                var category = FileExtensionClassifier.Classify(filePath).ToString();
                var entry = new FileFindingDto
                {
                    Path = info.FullName,
                    Name = info.Name,
                    Extension = string.IsNullOrEmpty(info.Extension) ? "(none)" : info.Extension.ToLowerInvariant(),
                    SizeBytes = size,
                    ModifiedAtUtc = info.LastWriteTimeUtc,
                    Category = category
                };

                totalMatches++;
                totalFlaggedBytes += size;
                var prev = categoryStats.TryGetValue(category, out var s) ? s : (Bytes: 0L, Files: 0L);
                categoryStats[category] = (prev.Bytes + size, prev.Files + 1);

                heap.Enqueue(entry, size);
                if (heap.Count > MaxEntries)
                    heap.Dequeue();
            }

            var result = BuildResult();
            ApplyFindingTotals(job, result);
            return result;
        }
        finally
        {
            job.Result = BuildResult();
        }
    }
}

