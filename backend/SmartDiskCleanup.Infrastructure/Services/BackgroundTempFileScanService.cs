using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Exceptions;
using SmartDiskCleanup.Core.Interfaces;
using SmartDiskCleanup.Core.Models;
using SmartDiskCleanup.Infrastructure.Helpers;

namespace SmartDiskCleanup.Infrastructure.Services;

public class BackgroundTempFileScanService : FindingScanServiceBase, ITempFileScanService
{
    private const int MaxEntries = 500;

    public BackgroundTempFileScanService(
        IFileSystemService fileSystem,
        IScanHistoryRepository history,
        IScanFindingsRepository findings,
        ILogger<BackgroundTempFileScanService> logger,
        IHostApplicationLifetime lifetime)
        : base(fileSystem, history, findings, logger, lifetime)
    {
    }

    public override string ScanType => "TempFiles";

    public IReadOnlyList<TempLocationDto> GetLocations() => TemporaryFileRules.GetTempLocations();

    public async Task<ScanProgressDto> StartScanAsync(
        TempFileScanRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        var scope = (request?.Scope ?? "All").Trim();
        if (!scope.Equals("All", StringComparison.OrdinalIgnoreCase) &&
            !scope.Equals("UserTemp", StringComparison.OrdinalIgnoreCase) &&
            !scope.Equals("WindowsTemp", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException("Scope must be 'All', 'UserTemp', or 'WindowsTemp'.");
        }

        var locations = SelectLocations(scope)
            .Where(l => l.IsAvailable)
            .ToList();

        if (locations.Count == 0)
            throw new ValidationException("No accessible temporary directories were found for the selected scope.");

        var record = new ScanRecord
        {
            Drive = Path.GetPathRoot(locations[0].Path)?.TrimEnd('\\'),
            RootPath = string.Join("; ", locations.Select(l => l.Path))
        };

        return await StartScanCoreAsync(
            record,
            job => Task.FromResult(RunScan(job, locations)),
            cancellationToken);
    }

    private static IEnumerable<TempLocationDto> SelectLocations(string scope)
    {
        var all = TemporaryFileRules.GetTempLocations();
        if (scope.Equals("WindowsTemp", StringComparison.OrdinalIgnoreCase))
            return all.Where(l => l.Name.Equals("Windows Temp", StringComparison.OrdinalIgnoreCase));

        if (scope.Equals("UserTemp", StringComparison.OrdinalIgnoreCase))
            return all.Where(l => !l.Name.Equals("Windows Temp", StringComparison.OrdinalIgnoreCase));

        return all;
    }

    private FindingsResultDto RunScan(FindingJob job, IReadOnlyList<TempLocationDto> locations)
    {
        var ct = job.Cts.Token;
        var heap = new PriorityQueue<FileFindingDto, long>();
        var categoryStats = new Dictionary<string, (long Bytes, long Files)>(StringComparer.OrdinalIgnoreCase);
        long totalCandidates = 0;
        long totalFlaggedBytes = 0;

        FindingsResultDto BuildResult() => new()
        {
            ScanId = job.Record.Id,
            ScanType = ScanType,
            TotalResultCount = (int)Math.Min(int.MaxValue, totalCandidates),
            TotalFlaggedBytes = totalFlaggedBytes,
            Truncated = totalCandidates > MaxEntries,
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
            Summary = $"Found {totalCandidates:N0} temporary file candidates across {locations.Count} temp location(s)."
        };

        try
        {
            foreach (var location in locations)
            {
                ct.ThrowIfCancellationRequested();
                var prefix = location.Path.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

                // allowProtectedRoot is safe here: location comes only from the validated allowlist above,
                // and reparse points plus sensitive system directory names are still skipped.
                foreach (var filePath in SafeDirectoryTraversal.EnumerateFiles(
                    location.Path, FileSystem, ct,
                    onError: (path, ex) => RecordError(job, path, ex),
                    onDirectoryVisited: () => IncrementDirectories(job),
                    allowProtectedRoot: true))
                {
                    ct.ThrowIfCancellationRequested();
                    if (!FileIsInside(filePath, prefix)) continue;

                    if (!FileMetadataReader.TryRead(filePath, out var info, out var error))
                    {
                        if (error is not null) RecordError(job, filePath, error);
                        continue;
                    }

                    var size = Math.Max(0, info!.Length);
                    IncrementScanned(job, size);
                    if (!TemporaryFileRules.IsTemporaryCandidate(info.FullName)) continue;

                    var category = TemporaryFileRules.GetCategory(info.FullName);
                    var entry = new FileFindingDto
                    {
                        Path = info.FullName,
                        Name = info.Name,
                        Extension = string.IsNullOrEmpty(info.Extension) ? "(none)" : info.Extension.ToLowerInvariant(),
                        SizeBytes = size,
                        ModifiedAtUtc = info.LastWriteTimeUtc,
                        Category = category,
                        Location = location.Name
                    };

                    totalCandidates++;
                    totalFlaggedBytes += size;
                    var prev = categoryStats.TryGetValue(category, out var s) ? s : (Bytes: 0L, Files: 0L);
                    categoryStats[category] = (prev.Bytes + size, prev.Files + 1);

                    heap.Enqueue(entry, size);
                    if (heap.Count > MaxEntries)
                        heap.Dequeue();
                }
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

    private static bool FileIsInside(string path, string normalizedRootWithSeparator)
    {
        try
        {
            return Path.GetFullPath(path).StartsWith(normalizedRootWithSeparator, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }
}

