using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Exceptions;
using SmartDiskCleanup.Core.Interfaces;
using SmartDiskCleanup.Core.Models;
using SmartDiskCleanup.Infrastructure.Helpers;

namespace SmartDiskCleanup.Infrastructure.Services;

public class BackgroundDuplicateFileScanService : FindingScanServiceBase, IDuplicateFileScanService
{
    private const int MaxCandidateFiles = 50000;
    private const int MaxGroups = 100;
    private const int MaxFilesPerGroup = 10;
    private const long MinAllowedBytes = 1024;
    private const long MaxAllowedFileBytes = 4L * 1024 * 1024 * 1024;

    private readonly IDriveInfoService _driveInfo;
    private readonly IHashService _hash;

    public BackgroundDuplicateFileScanService(
        IDriveInfoService driveInfo,
        IHashService hash,
        IFileSystemService fileSystem,
        IScanHistoryRepository history,
        IScanFindingsRepository findings,
        ILogger<BackgroundDuplicateFileScanService> logger,
        IHostApplicationLifetime lifetime)
        : base(fileSystem, history, findings, logger, lifetime)
    {
        _driveInfo = driveInfo;
        _hash = hash;
    }

    public override string ScanType => "Duplicates";

    public async Task<ScanProgressDto> StartScanAsync(
        DuplicateScanRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalized = DriveNameParser.Normalize(request.DriveName);
        var drive = _driveInfo.GetDrives()
            .FirstOrDefault(d => string.Equals(d.Name, normalized, StringComparison.OrdinalIgnoreCase));

        if (drive is null)
            throw new ValidationException($"Drive '{normalized}' was not found on this system.");
        if (!drive.IsReady)
            throw new ValidationException($"Drive '{normalized}' is not ready or is inaccessible.");

        var minSizeBytes = Math.Clamp(request.MinSizeBytes, MinAllowedBytes, MaxAllowedFileBytes);
        var maxFileSizeBytes = request.MaxFileSizeBytes <= 0
            ? 512L * 1024 * 1024
            : Math.Clamp(request.MaxFileSizeBytes, minSizeBytes, MaxAllowedFileBytes);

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
            job => RunScanAsync(job, drive.RootPath, minSizeBytes, maxFileSizeBytes),
            cancellationToken);
    }

    private async Task<FindingsResultDto> RunScanAsync(
        FindingJob job,
        string root,
        long minSizeBytes,
        long maxFileSizeBytes)
    {
        var ct = job.Cts.Token;
        var sizeGroups = new Dictionary<long, List<FileInfo>>();
        int candidateCount = 0;
        FindingsResultDto? lastResult = null;

        FindingsResultDto BuildResult(
            List<DuplicateGroupDto> groups,
            int verifiedGroupCount,
            int verifiedFileCount,
            long redundantBytes,
            bool truncated)
        {
            var categoryStats = groups
                .SelectMany(g => g.Files)
                .GroupBy(f => f.Category, StringComparer.OrdinalIgnoreCase)
                .Select(g => new StorageCategoryStat
                {
                    Category = g.Key,
                    Bytes = g.Sum(f => f.SizeBytes),
                    Files = g.Count(),
                    Percent = redundantBytes > 0 ? Math.Round(g.Sum(f => f.SizeBytes) * 100d / redundantBytes, 1) : 0
                })
                .OrderByDescending(c => c.Bytes)
                .ToList();

            return new FindingsResultDto
            {
                ScanId = job.Record.Id,
                ScanType = ScanType,
                TotalResultCount = verifiedGroupCount,
                TotalFlaggedBytes = redundantBytes,
                Truncated = truncated,
                DuplicateGroups = groups,
                CategoryStats = categoryStats,
                Summary = $"Found {verifiedGroupCount:N0} SHA-256 verified duplicate groups " +
                          $"({verifiedFileCount:N0} files, {redundantBytes:N0} bytes redundant)."
            };
        }

        try
        {
            // Phase 1: size prefilter (metadata only, no file contents).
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
                if (size < minSizeBytes || size > maxFileSizeBytes) continue;

                if (candidateCount >= MaxCandidateFiles)
                {
                    RecordSkippedNote(job, $"Candidate limit reached; skipped: {filePath}");
                    continue;
                }

                if (!sizeGroups.TryGetValue(size, out var list))
                {
                    list = [];
                    sizeGroups[size] = list;
                }
                list.Add(info);
                candidateCount++;
            }

            // Phase 2: SHA-256 verification only for same-size groups.
            var verifiedGroups = new Dictionary<(long Size, string Hash), List<FileFindingDto>>();
            foreach (var (size, candidates) in sizeGroups)
            {
                if (candidates.Count < 2) continue;

                foreach (var candidate in candidates)
                {
                    ct.ThrowIfCancellationRequested();

                    if (!FileMetadataReader.TryRead(candidate.FullName, out var current, out var readError) ||
                        current!.Length != size)
                    {
                        RecordSkippedNote(job, $"File changed or became unreadable during scan: {candidate.FullName}");
                        continue;
                    }

                    string hash;
                    try
                    {
                        hash = await _hash.ComputeSha256Async(candidate.FullName, ct);
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception ex) when (SafeDirectoryTraversal.IsRecoverableFileSystemException(ex))
                    {
                        RecordError(job, candidate.FullName, ex);
                        continue;
                    }

                    // Re-check size after hashing to detect a file modified during hashing.
                    if (!FileMetadataReader.TryRead(candidate.FullName, out var after, out _) ||
                        after!.Length != size)
                    {
                        RecordSkippedNote(job, $"File changed during hashing: {candidate.FullName}");
                        continue;
                    }

                    var key = (size, hash);
                    if (!verifiedGroups.TryGetValue(key, out var group))
                    {
                        group = [];
                        verifiedGroups[key] = group;
                    }

                    group.Add(new FileFindingDto
                    {
                        Path = current.FullName,
                        Name = current.Name,
                        Extension = string.IsNullOrEmpty(current.Extension)
                            ? "(none)"
                            : current.Extension.ToLowerInvariant(),
                        SizeBytes = size,
                        ModifiedAtUtc = current.LastWriteTimeUtc,
                        Category = FileExtensionClassifier.Classify(current.FullName).ToString(),
                        HashSha256 = hash
                    });
                }
            }

            var orderedGroups = verifiedGroups
                .Where(kv => kv.Value.Count >= 2)
                .Select(kv => new DuplicateGroupDto
                {
                    HashSha256 = kv.Key.Hash,
                    SizeBytes = kv.Key.Size,
                    TotalBytes = kv.Value.Sum(f => f.SizeBytes),
                    RedundantBytes = (kv.Value.Count - 1) * kv.Key.Size,
                    Files = kv.Value.OrderBy(f => f.Path, StringComparer.OrdinalIgnoreCase).ToList()
                })
                .OrderByDescending(g => g.RedundantBytes)
                .ThenByDescending(g => g.Files.Count)
                .ToList();

            long redundantBytes = orderedGroups.Sum(g => g.RedundantBytes);
            int verifiedFileCount = orderedGroups.Sum(g => g.Files.Count);
            var cappedGroups = orderedGroups
                .Take(MaxGroups)
                .Select(g => new DuplicateGroupDto
                {
                    HashSha256 = g.HashSha256,
                    SizeBytes = g.SizeBytes,
                    TotalBytes = g.TotalBytes,
                    RedundantBytes = g.RedundantBytes,
                    Files = g.Files.Take(MaxFilesPerGroup).ToList()
                })
                .ToList();

            var result = BuildResult(
                cappedGroups,
                orderedGroups.Count,
                verifiedFileCount,
                redundantBytes,
                orderedGroups.Count > MaxGroups || orderedGroups.Any(g => g.Files.Count > MaxFilesPerGroup));
            lastResult = result;
            ApplyFindingTotals(job, result);
            return result;
        }
        finally
        {
            job.Result = lastResult ?? BuildResult([], 0, 0, 0, false);
        }
    }
}
