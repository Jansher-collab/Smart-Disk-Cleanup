using System.Collections.Concurrent;
using System.Security;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Enums;
using SmartDiskCleanup.Core.Exceptions;
using SmartDiskCleanup.Core.Interfaces;
using SmartDiskCleanup.Core.Models;
using SmartDiskCleanup.Infrastructure.Helpers;

namespace SmartDiskCleanup.Infrastructure.Services;

public class BackgroundDriveAnalysisService : IDriveAnalysisService, IHostedService
{
    private const int MaxRecordedErrors = 25;
    private const int MaxRetainedJobs = 50;
    private const int ProgressUpdateIntervalFiles = 200;

    private readonly IDriveInfoService _driveInfo;
    private readonly IFileSystemService _fileSystem;
    private readonly IScanHistoryRepository _history;
    private readonly ILogger<BackgroundDriveAnalysisService> _logger;
    private readonly IHostApplicationLifetime _lifetime;
    private readonly ConcurrentDictionary<string, ScanJob> _jobs = new();

    public BackgroundDriveAnalysisService(
        IDriveInfoService driveInfo,
        IFileSystemService fileSystem,
        IScanHistoryRepository history,
        ILogger<BackgroundDriveAnalysisService> logger,
        IHostApplicationLifetime lifetime)
    {
        _driveInfo = driveInfo;
        _fileSystem = fileSystem;
        _history = history;
        _logger = logger;
        _lifetime = lifetime;
    }

    public async Task<ScanProgressDto> StartScanAsync(string driveName, CancellationToken cancellationToken = default)
    {
        var normalized = DriveNameParser.Normalize(driveName);
        var drive = _driveInfo.GetDrives()
            .FirstOrDefault(d => string.Equals(d.Name, normalized, StringComparison.OrdinalIgnoreCase));

        if (drive is null)
            throw new ValidationException($"Drive '{normalized}' was not found on this system.");
        if (!drive.IsReady)
            throw new ValidationException($"Drive '{normalized}' is not ready or is inaccessible.");

        var now = DateTime.UtcNow;
        var record = new ScanRecord
        {
            Id = ObjectId.GenerateNewId().ToString(),
            Drive = drive.Name,
            RootPath = drive.RootPath,
            DriveLabel = drive.Label,
            DriveType = drive.DriveType,
            DriveFormat = drive.DriveFormat,
            DriveTotalBytes = drive.TotalBytes,
            DriveUsedBytes = drive.UsedBytes,
            DriveFreeBytes = drive.FreeBytes,
            UsagePercent = drive.UsagePercent,
            Status = ScanStatus.Pending.ToString(),
            StartedAtUtc = now,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        // Background work must outlive the initiating HTTP request; only app shutdown cancels it.
        var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.ApplicationStopping);
        var job = new ScanJob(record, linkedCts);
        _jobs[record.Id] = job;
        TrimJobs();

        try
        {
            await PersistAsync(record, isNew: true, CancellationToken.None);
            job.Task = Task.Run(() => RunScanAsync(job));
        }
        catch
        {
            _jobs.TryRemove(record.Id, out _);
            linkedCts.Dispose();
            throw;
        }

        return Snapshot(job);
    }

    public async Task<ScanProgressDto?> GetProgressAsync(string scanId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(scanId)) return null;

        if (_jobs.TryGetValue(scanId, out var job))
            return Snapshot(job);

        try
        {
            var record = await _history.GetByIdAsync(scanId, cancellationToken);
            return record is null ? null : ScanProgressDto.FromRecord(record);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not load scan {ScanId} from history.", scanId);
            return null;
        }
    }

    public bool TryCancel(string scanId)
    {
        if (string.IsNullOrWhiteSpace(scanId)) return false;
        if (!_jobs.TryGetValue(scanId, out var job)) return false;

        lock (job.SyncRoot)
        {
            if (job.Record.Status is not (nameof(ScanStatus.Pending) or nameof(ScanStatus.Running)))
                return false;
        }

        lock (job.SyncRoot)
        {
            try { job.Cts.Cancel(); }
            catch (ObjectDisposedException) { return false; }
        }
        return true;
    }

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        foreach (var job in _jobs.Values)
        {
            try { job.Cts.Cancel(); } catch { /* ignore */ }
        }

        var tasks = _jobs.Values.Select(j => j.Task).Where(t => t is not null).Cast<Task>().ToArray();
        if (tasks.Length == 0) return;

        try
        {
            await Task.WhenAny(Task.WhenAll(tasks), Task.Delay(TimeSpan.FromSeconds(5), cancellationToken));
        }
        catch (OperationCanceledException)
        {
            // Shutdown requested.
        }
    }

    private async Task RunScanAsync(ScanJob job)
    {
        var ct = job.Cts.Token;
        var record = job.Record;
        var categoryStats = new Dictionary<FileCategory, (long Bytes, long Files)>();
        var folders = new Dictionary<string, FolderUsageStat>(StringComparer.OrdinalIgnoreCase);
        var root = record.RootPath ?? record.Drive ?? string.Empty;

        lock (job.SyncRoot)
        {
            record.Status = ScanStatus.Running.ToString();
            record.Summary = "Scan in progress";
        }

        try
        {
            long filesSinceUpdate = 0;

            foreach (var filePath in SafeDirectoryTraversal.EnumerateFiles(
                root, _fileSystem, ct,
                onError: (path, ex) => RecordError(job, path, ex),
                onDirectoryVisited: () =>
                {
                    lock (job.SyncRoot)
                    {
                        record.DirectoriesScanned++;
                        record.UpdatedAtUtc = DateTime.UtcNow;
                    }
                }))
            {
                ct.ThrowIfCancellationRequested();

                long length;
                try
                {
                    var fileInfo = new FileInfo(filePath);
                    if ((fileInfo.Attributes & FileAttributes.ReparsePoint) != 0)
                        continue;
                    length = Math.Max(0, fileInfo.Length);
                }
                catch (Exception ex) when (SafeDirectoryTraversal.IsRecoverableFileSystemException(ex))
                {
                    RecordError(job, filePath, ex);
                    continue;
                }

                var folderKey = ResolveTopLevelFolder(root, Path.GetDirectoryName(filePath) ?? root);
                var category = FileExtensionClassifier.Classify(filePath);
                var previous = categoryStats.TryGetValue(category, out var s) ? s : (Bytes: 0L, Files: 0L);
                categoryStats[category] = (previous.Bytes + length, previous.Files + 1);

                if (folderKey is not null)
                {
                    if (!folders.TryGetValue(folderKey, out var folder))
                    {
                        folder = new FolderUsageStat { Path = folderKey };
                        folders[folderKey] = folder;
                    }
                    folder.Bytes += length;
                    folder.Files++;
                }

                lock (job.SyncRoot)
                {
                    record.TotalFilesScanned++;
                    record.TotalBytesScanned += length;
                    filesSinceUpdate++;
                    if (filesSinceUpdate >= ProgressUpdateIntervalFiles)
                    {
                        filesSinceUpdate = 0;
                    }
                    record.UpdatedAtUtc = DateTime.UtcNow;
                }
            }

            lock (job.SyncRoot)
            {
                ApplyStats(job, categoryStats, folders);
                record.Status = ScanStatus.Completed.ToString();
                record.CompletedAtUtc = DateTime.UtcNow;
                record.UpdatedAtUtc = DateTime.UtcNow;
                record.Summary = $"Scanned {record.TotalFilesScanned:N0} files across {record.DirectoriesScanned:N0} directories.";
            }
        }
        catch (OperationCanceledException)
        {
            lock (job.SyncRoot)
            {
                ApplyStats(job, categoryStats, folders);
                record.Status = ScanStatus.Cancelled.ToString();
                record.CompletedAtUtc = DateTime.UtcNow;
                record.UpdatedAtUtc = DateTime.UtcNow;
                record.Summary = $"Scan cancelled after {record.TotalFilesScanned:N0} files.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Scan {ScanId} failed.", record.Id);
            lock (job.SyncRoot)
            {
                ApplyStats(job, categoryStats, folders);
                record.Status = ScanStatus.Failed.ToString();
                record.CompletedAtUtc = DateTime.UtcNow;
                record.UpdatedAtUtc = DateTime.UtcNow;
                record.ErrorMessage = $"Scan failed ({ex.GetType().Name}). Details are logged locally.";
                record.Summary = "Scan failed.";
            }
        }
        finally
        {
            lock (job.SyncRoot)
            {
                try { job.Cts.Dispose(); } catch { /* ignore */ }
            }
            await PersistAsync(record, isNew: false, CancellationToken.None);
        }
    }

    private static void ApplyStats(
        ScanJob job,
        Dictionary<FileCategory, (long Bytes, long Files)> categoryStats,
        Dictionary<string, FolderUsageStat> folders)
    {
        var record = job.Record;
        var totalBytes = record.TotalBytesScanned;
        record.CategoryStats = categoryStats
            .Select(kv => new StorageCategoryStat
            {
                Category = kv.Key.ToString(),
                Bytes = kv.Value.Bytes,
                Files = kv.Value.Files,
                Percent = totalBytes > 0 ? Math.Round(kv.Value.Bytes * 100d / totalBytes, 1) : 0
            })
            .OrderByDescending(c => c.Bytes)
            .ToList();

        record.TopFolders = folders.Values
            .OrderByDescending(f => f.Bytes)
            .Take(10)
            .ToList();
    }

    private void RecordError(ScanJob job, string path, Exception ex)
    {
        lock (job.SyncRoot)
        {
            job.Record.ErrorCount++;
            if (job.Record.ScanErrors.Count < MaxRecordedErrors)
            {
                var reason = ex is UnauthorizedAccessException ? "Access denied" : ex.GetType().Name;
                job.Record.ScanErrors.Add($"{reason}: {path}");
            }
        }
    }

    private static string? ResolveTopLevelFolder(string root, string currentDir)
    {
        var normalizedRoot = Path.GetFullPath(root)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        string cursor = currentDir;
        while (true)
        {
            var parent = Path.GetDirectoryName(cursor);
            if (string.IsNullOrWhiteSpace(parent)) return null;

            var normalizedParent = parent.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (string.Equals(normalizedParent, normalizedRoot, StringComparison.OrdinalIgnoreCase))
                return cursor;

            cursor = parent;
        }
    }

    private static bool IsRecoverableFileSystemException(Exception ex) =>
        ex is UnauthorizedAccessException or IOException or DirectoryNotFoundException
            or FileNotFoundException or PathTooLongException or SecurityException;

    private static string NormalizeDriveName(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            throw new ValidationException("A drive name is required (for example, 'C:').");

        var trimmed = input.Trim().Replace("/", "\\");
        if (trimmed.Length == 1 && char.IsLetter(trimmed[0]))
            trimmed += ":";
        if (trimmed.EndsWith("\\", StringComparison.Ordinal))
            trimmed = trimmed.TrimEnd('\\');

        if (trimmed.Length != 2 || !char.IsLetter(trimmed[0]) || trimmed[1] != ':')
            throw new ValidationException("Invalid drive name. Use a Windows drive letter such as 'C:'.");

        return char.ToUpperInvariant(trimmed[0]) + ":";
    }

    private async Task PersistAsync(ScanRecord record, bool isNew, CancellationToken cancellationToken)
    {
        try
        {
            if (isNew)
                await _history.InsertAsync(record, cancellationToken);
            else
                await _history.ReplaceAsync(record, cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Could not persist scan metadata for {ScanId} to MongoDB.", record.Id);
        }
    }

    private void TrimJobs()
    {
        if (_jobs.Count <= MaxRetainedJobs) return;

        var removableCount = Math.Max(1, _jobs.Count - MaxRetainedJobs);
        var removable = _jobs.Values
            .Where(j => j.Task is { IsCompleted: true })
            .OrderBy(j => j.Record.CompletedAtUtc ?? j.Record.StartedAtUtc)
            .Take(removableCount)
            .ToList();

        foreach (var job in removable)
        {
            if (_jobs.TryRemove(job.Record.Id, out _))
            {
                lock (job.SyncRoot)
                {
                    try { job.Cts.Dispose(); } catch { /* ignore */ }
                }
            }
        }
    }

    private static ScanProgressDto Snapshot(ScanJob job)
    {
        lock (job.SyncRoot)
        {
            return ScanProgressDto.FromRecord(job.Record);
        }
    }

    private sealed class ScanJob
    {
        public ScanJob(ScanRecord record, CancellationTokenSource cts)
        {
            Record = record;
            Cts = cts;
        }

        public ScanRecord Record { get; }
        public CancellationTokenSource Cts { get; }
        public Task? Task { get; set; }
        public object SyncRoot { get; } = new();
    }
}
