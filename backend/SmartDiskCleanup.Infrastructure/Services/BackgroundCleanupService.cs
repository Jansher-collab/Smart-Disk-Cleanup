using System.Collections.Concurrent;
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

/// <summary>
/// Background, Recycle-Bin-only cleanup manager. Revalidates every path and its scanned metadata
/// immediately before recycling so changed, locked, protected, or unsafe files are never removed.
/// </summary>
public sealed class BackgroundCleanupService : ICleanupService, IHostedService
{
    private const int MaxItems = 500;
    private const int MaxRecordedErrors = 25;
    private const int MaxRetainedJobs = 50;

    private readonly IFileSystemService _fileSystem;
    private readonly IScanHistoryRepository _scanHistory;
    private readonly IScanFindingsRepository _scanFindings;
    private readonly IRepository<CleanupRecord> _cleanupHistory;
    private readonly IDriveInfoService _driveInfo;
    private readonly IRecycleBinService _recycleBin;
    private readonly ILogger<BackgroundCleanupService> _logger;
    private readonly IHostApplicationLifetime _lifetime;

    private readonly ConcurrentDictionary<string, CleanupJob> _jobs = new();
    private readonly ConcurrentDictionary<string, string> _activePaths = new(StringComparer.OrdinalIgnoreCase);

    public BackgroundCleanupService(
        IFileSystemService fileSystem,
        IScanHistoryRepository scanHistory,
        IScanFindingsRepository scanFindings,
        IRepository<CleanupRecord> cleanupHistory,
        IDriveInfoService driveInfo,
        IRecycleBinService recycleBin,
        ILogger<BackgroundCleanupService> logger,
        IHostApplicationLifetime lifetime)
    {
        _fileSystem = fileSystem;
        _scanHistory = scanHistory;
        _scanFindings = scanFindings;
        _cleanupHistory = cleanupHistory;
        _driveInfo = driveInfo;
        _recycleBin = recycleBin;
        _logger = logger;
        _lifetime = lifetime;
    }

    public async Task<IReadOnlyList<CleanupCandidateDto>> GetCandidatesAsync(
        string? scanId = null,
        CancellationToken cancellationToken = default)
    {
        ScanFindingDocument? document;
        if (!string.IsNullOrWhiteSpace(scanId))
        {
            document = await _scanFindings.GetByScanIdAsync(scanId, cancellationToken);
            if (document is null)
                throw new NotFoundException($"Scan findings '{scanId}' were not found.");
        }
        else
        {
            var recentScans = await _scanHistory.GetRecentAsync(30, cancellationToken);
            var latestTempScan = recentScans.FirstOrDefault(r =>
                string.Equals(r.ScanType, "TempFiles", StringComparison.OrdinalIgnoreCase));
            document = latestTempScan is null
                ? null
                : await _scanFindings.GetByScanIdAsync(latestTempScan.Id, cancellationToken);
        }

        if (document is null) return [];

        return document.Entries.Take(MaxItems)
            .Select(entry => BuildCandidate(
                entry.Path,
                entry.Name,
                entry.Extension,
                entry.SizeBytes,
                entry.ModifiedAtUtc,
                entry.Category,
                entry.Location,
                document.ScanId,
                document.ScanType))
            .ToList();
    }

    public Task<CleanupValidationDto> ValidateAsync(
        CleanupRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var items = request?.Items ?? [];
        if (items.Count > MaxItems)
            throw new ValidationException($"At most {MaxItems} files can be validated at once.");

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var evaluated = new List<CleanupCandidateDto>();
        foreach (var item in items)
        {
            var candidate = EvaluateItem(
                item,
                seen,
                scanId: request?.ScanId,
                scanType: "CleanupValidation");
            evaluated.Add(candidate);
        }

        return Task.FromResult(new CleanupValidationDto
        {
            ValidCount = evaluated.Count(c => c.Eligibility == nameof(CleanupEligibility.Eligible)),
            InvalidCount = evaluated.Count - evaluated.Count(c => c.Eligibility == nameof(CleanupEligibility.Eligible)),
            Items = evaluated
        });
    }

    public async Task<CleanupProgressDto> StartCleanupAsync(
        CleanupRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
            throw new ValidationException("A cleanup request is required.");
        if (!request.Confirm)
            throw new ValidationException("Explicit confirmation is required before any cleanup operation.");
        if (!request.UseRecycleBin)
            throw new ValidationException("Permanent deletion is not allowed. Files can only be sent to the Recycle Bin.");

        var items = request.Items ?? [];
        if (items.Count == 0)
            throw new ValidationException("Select at least one file for cleanup.");
        if (items.Count > MaxItems)
            throw new ValidationException($"At most {MaxItems} files can be cleaned in one operation.");

        // Revalidate every requested path before creating a job. Protected or ineligible paths
        // reject the whole operation; missing/locked files are allowed through to be skipped safely.
        var accepted = new List<CleanupItemRequest>(items.Count);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var normalizedByPath = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items)
        {
            var eligibility = CleanupEligibilityRules.Evaluate(
                item.Path, _fileSystem, out var reason, out _);

            if (eligibility is CleanupEligibility.Protected or CleanupEligibility.Ineligible)
            {
                throw new ValidationException(
                    $"File '{item.Path}' is not eligible for cleanup: {reason}");
            }

            var normalized = CleanupEligibilityRules.NormalizeLocalPath(item.Path) ?? item.Path;
            if (seen.Add(normalized))
            {
                accepted.Add(item);
                normalizedByPath[item.Path] = normalized;
            }
        }

        // Avoid duplicate or overlapping cleanup operations.
        var paths = normalizedByPath.Values.ToArray();
        var overlapping = paths.FirstOrDefault(p => _activePaths.ContainsKey(p));
        if (overlapping is not null)
            throw new ConflictException(
                $"One or more selected files are already part of an active cleanup operation ('{overlapping}').");

        var driveRoots = paths
            .Select(p => Path.GetPathRoot(p))
            .OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var now = DateTime.UtcNow;
        var record = new CleanupRecord
        {
            Id = ObjectId.GenerateNewId().ToString(),
            ScanId = request.ScanId,
            Status = CleanupStatus.Pending.ToString(),
            StartedAtUtc = now,
            FilesRequested = accepted.Count,
            UsedRecycleBin = true,
            DriveName = driveRoots.Count == 1 ? driveRoots[0] : null,
            BytesBefore = GetFreeBytes(driveRoots),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        // Background work must outlive the initiating HTTP request; only app shutdown cancels it.
        var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.ApplicationStopping);
        var job = new CleanupJob(record, accepted, normalizedByPath, linkedCts);

        var reserved = new List<string>(paths.Length);
        foreach (var path in paths)
        {
            if (!_activePaths.TryAdd(path, record.Id))
            {
                foreach (var added in reserved) _activePaths.TryRemove(added, out _);
                linkedCts.Dispose();
                throw new ConflictException(
                    $"One or more selected files are already part of an active cleanup operation ('{path}').");
            }
            reserved.Add(path);
        }

        _jobs[record.Id] = job;
        TrimJobs();

        try
        {
            await PersistHistoryAsync(record, isNew: true, CancellationToken.None);
            job.Task = Task.Run(() => RunJobAsync(job, driveRoots));
        }
        catch
        {
            _jobs.TryRemove(record.Id, out _);
            foreach (var path in reserved) _activePaths.TryRemove(path, out _);
            linkedCts.Dispose();
            throw;
        }

        lock (job.SyncRoot)
        {
            return ToProgress(record);
        }
    }

    public Task<CleanupProgressDto?> GetProgressAsync(
        string cleanupId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(cleanupId)) return Task.FromResult<CleanupProgressDto?>(null);

        if (_jobs.TryGetValue(cleanupId, out var job))
        {
            lock (job.SyncRoot)
            {
                return Task.FromResult<CleanupProgressDto?>(ToProgress(job.Record));
            }
        }

        return LoadHistoryAsync(cleanupId, cancellationToken);
    }

    public bool TryCancel(string cleanupId)
    {
        if (string.IsNullOrWhiteSpace(cleanupId) || !_jobs.TryGetValue(cleanupId, out var job))
            return false;

        lock (job.SyncRoot)
        {
            if (job.Record.Status is not (nameof(CleanupStatus.Pending) or nameof(CleanupStatus.Running)))
                return false;
        }

        lock (job.SyncRoot)
        {
            try { job.Cts.Cancel(); }
            catch (ObjectDisposedException) { return false; }
        }
        return true;
    }

    public async Task<CleanupResultDto?> GetResultAsync(
        string cleanupId,
        CancellationToken cancellationToken = default)
    {
        var progress = await GetProgressAsync(cleanupId, cancellationToken);
        if (progress is null) return null;

        return new CleanupResultDto
        {
            CleanupId = progress.CleanupId,
            ScanId = progress.ScanId,
            Status = progress.Status,
            DriveName = progress.DriveName,
            FilesRequested = progress.FilesRequested,
            FilesSucceeded = progress.FilesSucceeded,
            FilesSkipped = progress.FilesSkipped,
            FilesFailed = progress.FilesFailed,
            BytesReclaimed = progress.BytesReclaimed,
            BytesBefore = progress.BytesBefore,
            BytesAfter = progress.BytesAfter,
            UsedRecycleBin = progress.UsedRecycleBin,
            StartedAtUtc = progress.StartedAtUtc,
            CompletedAtUtc = progress.CompletedAtUtc,
            Summary = progress.Summary,
            ErrorMessage = progress.ErrorMessage,
            Errors = progress.Errors
        };
    }

    public async Task<IReadOnlyList<CleanupProgressDto>> GetHistoryAsync(
        int limit = 20,
        CancellationToken cancellationToken = default)
    {
        var clamped = Math.Clamp(limit, 1, 50);
        try
        {
            var records = await _cleanupHistory.GetAllAsync(cancellationToken);
            return records.Take(clamped).Select(ToProgress).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not load cleanup history from MongoDB.");
            return [];
        }
    }

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        foreach (var job in _jobs.Values)
        {
            try { job.Cts.Cancel(); } catch { /* ignore disposed tokens */ }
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

    private async Task RunJobAsync(CleanupJob job, IReadOnlyList<string> driveRoots)
    {
        var record = job.Record;
        lock (job.SyncRoot)
        {
            record.Status = CleanupStatus.Running.ToString();
            record.Summary = "Cleanup in progress";
            record.BytesBefore = GetFreeBytes(driveRoots);
        }

        var cancelled = false;
        try
        {
            foreach (var item in job.Items)
            {
                job.Cts.Token.ThrowIfCancellationRequested();

                var eligibility = CleanupEligibilityRules.Evaluate(
                    item.Path, _fileSystem, out var reason, out var info);

                if (eligibility != CleanupEligibility.Eligible || info is null)
                {
                    Skip(job, item.Path, reason ?? "File is no longer eligible for cleanup.");
                    continue;
                }

                if (!CleanupEligibilityRules.MatchesScannedMetadata(info, item))
                {
                    Skip(job, item.Path, "File changed since scan; rescan required before cleanup.");
                    continue;
                }

                bool recycled;
                string? error = null;
                try
                {
                    recycled = _recycleBin.TrySendToRecycleBin(item.Path, out error);
                }
                catch (Exception ex) when (SafeDirectoryTraversal.IsRecoverableFileSystemException(ex))
                {
                    recycled = false;
                    error = $"{ex.GetType().Name}: {ex.Message}";
                }

                if (recycled)
                {
                    lock (job.SyncRoot)
                    {
                        record.FilesDeleted++;
                        record.FilesProcessed++;
                        record.BytesReclaimed += Math.Max(0, info.Length);
                        record.UpdatedAtUtc = DateTime.UtcNow;
                    }
                }
                else
                {
                    Fail(job, item.Path, error ?? "Windows did not confirm the Recycle Bin operation.");
                }
            }
        }
        catch (OperationCanceledException)
        {
            cancelled = true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Cleanup job {CleanupId} failed unexpectedly.", record.Id);
            lock (job.SyncRoot)
            {
                record.ErrorMessage = $"Cleanup failed ({ex.GetType().Name}). Details are logged locally.";
            }
        }
        finally
        {
            lock (job.SyncRoot)
            {
                record.BytesAfter = GetFreeBytes(driveRoots);
                record.CompletedAtUtc = DateTime.UtcNow;
                record.UpdatedAtUtc = record.CompletedAtUtc ?? DateTime.UtcNow;

                if (cancelled)
                {
                    record.Status = record.FilesDeleted > 0
                        ? CleanupStatus.PartiallyCompleted.ToString()
                        : CleanupStatus.Cancelled.ToString();
                    record.Summary = $"Cleanup cancelled: {record.FilesDeleted} moved to Recycle Bin, " +
                                     $"{record.FilesSkipped} skipped, {record.FilesFailed} failed.";
                }
                else if (record.FilesFailed == 0 && record.FilesSkipped == 0)
                {
                    record.Status = CleanupStatus.Completed.ToString();
                    record.Summary = $"{record.FilesDeleted} file(s) moved to the Recycle Bin " +
                                     $"({record.BytesReclaimed:N0} bytes).";
                }
                else if (record.FilesDeleted > 0 || record.FilesSkipped > 0)
                {
                    record.Status = CleanupStatus.PartiallyCompleted.ToString();
                    record.Summary = $"{record.FilesDeleted} moved to Recycle Bin, " +
                                     $"{record.FilesSkipped} skipped, {record.FilesFailed} failed.";
                }
                else
                {
                    record.Status = CleanupStatus.Failed.ToString();
                    record.Summary = $"No files were moved to the Recycle Bin: " +
                                     $"{record.FilesSkipped} skipped, {record.FilesFailed} failed.";
                }
            }

            foreach (var path in job.NormalizedPaths.Values)
                _activePaths.TryRemove(path, out _);

            lock (job.SyncRoot)
            {
                try { job.Cts.Dispose(); } catch { /* ignore */ }
            }
            await PersistHistoryAsync(record, isNew: false, CancellationToken.None);
        }
    }

    private static void Skip(CleanupJob job, string path, string reason)
    {
        lock (job.SyncRoot)
        {
            job.Record.FilesSkipped++;
            job.Record.FilesProcessed++;
            job.Record.UpdatedAtUtc = DateTime.UtcNow;
            RecordJobError(job.Record, $"Skipped ({reason}): {path}");
        }
    }

    private static void Fail(CleanupJob job, string path, string reason)
    {
        lock (job.SyncRoot)
        {
            job.Record.FilesFailed++;
            job.Record.FilesProcessed++;
            job.Record.UpdatedAtUtc = DateTime.UtcNow;
            RecordJobError(job.Record, $"Failed ({reason}): {path}");
        }
    }

    private static void RecordJobError(CleanupRecord record, string entry)
    {
        if (record.CleanupErrors.Count < MaxRecordedErrors)
            record.CleanupErrors.Add(entry);
    }

    private long GetFreeBytes(IReadOnlyList<string> driveRoots)
    {
        if (driveRoots.Count == 0) return 0;
        try
        {
            var drives = _driveInfo.GetDrives();
            long total = 0;
            foreach (var root in driveRoots)
            {
                var match = drives.FirstOrDefault(d =>
                    string.Equals(d.Name.TrimEnd('\\'), root.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase));
                if (match is not null) total += match.FreeBytes;
            }
            return total;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not read before/after drive capacity for cleanup.");
            return 0;
        }
    }

    private CleanupCandidateDto BuildCandidate(
        string path,
        string name,
        string extension,
        long sizeBytes,
        DateTime modifiedAtUtc,
        string category,
        string? location,
        string? scanId,
        string? scanType)
    {
        var candidate = EvaluateItem(
            new CleanupItemRequest
            {
                Path = path,
                ExpectedSizeBytes = sizeBytes,
                ExpectedModifiedAtUtc = modifiedAtUtc
            },
            seen: null,
            scanId: scanId,
            scanType: scanType);

        candidate.Name = string.IsNullOrWhiteSpace(name) ? Path.GetFileName(path) : name;
        candidate.Extension = string.IsNullOrWhiteSpace(extension) ? "(none)" : extension;
        candidate.Category = string.IsNullOrWhiteSpace(category) ? "Other" : category;
        candidate.Location = location;
        return candidate;
    }

    private CleanupCandidateDto EvaluateItem(
        CleanupItemRequest item,
        HashSet<string>? seen,
        string? scanId,
        string? scanType)
    {
        var eligibility = CleanupEligibilityRules.Evaluate(
            item.Path, _fileSystem, out var reason, out var info);
        var isDuplicate = seen is not null &&
            !seen.Add(CleanupEligibilityRules.NormalizeLocalPath(item.Path) ?? item.Path);

        if (eligibility == CleanupEligibility.Eligible && info is not null)
        {
            if (!CleanupEligibilityRules.MatchesScannedMetadata(info, item))
            {
                eligibility = CleanupEligibility.Ineligible;
                reason = "File changed since scan; rescan required.";
            }
        }

        if (isDuplicate)
        {
            eligibility = CleanupEligibility.Ineligible;
            reason = "Duplicate path in request.";
        }

        return new CleanupCandidateDto
        {
            Path = item.Path,
            Name = Path.GetFileName(item.Path),
            Extension = Path.GetExtension(item.Path).TrimStart('.').ToLowerInvariant() is { Length: > 0 } ext
                ? "." + ext
                : "(none)",
            SizeBytes = info?.Length ?? item.ExpectedSizeBytes,
            ModifiedAtUtc = info?.LastWriteTimeUtc ?? item.ExpectedModifiedAtUtc,
            Category = TemporaryFileRules.GetCategory(item.Path),
            ScanId = scanId,
            ScanType = scanType,
            Eligibility = eligibility.ToString(),
            Reason = reason
        };
    }

    private async Task<CleanupProgressDto?> LoadHistoryAsync(string cleanupId, CancellationToken cancellationToken)
    {
        try
        {
            var record = await _cleanupHistory.GetByIdAsync(cleanupId, cancellationToken);
            return record is null ? null : ToProgress(record);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not load cleanup {CleanupId} from MongoDB.", cleanupId);
            return null;
        }
    }

    private async Task PersistHistoryAsync(CleanupRecord record, bool isNew, CancellationToken cancellationToken)
    {
        try
        {
            if (isNew)
                await _cleanupHistory.InsertAsync(record, cancellationToken);
            else
                await _cleanupHistory.ReplaceAsync(record, cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Could not persist cleanup metadata for {CleanupId} to MongoDB.", record.Id);
        }
    }

    private void TrimJobs()
    {
        if (_jobs.Count <= MaxRetainedJobs) return;
        var removable = _jobs.Values
            .Where(j =>
            {
                lock (j.SyncRoot)
                {
                    return j.Record.Status is not (nameof(CleanupStatus.Pending) or nameof(CleanupStatus.Running));
                }
            })
            .OrderBy(j => j.Record.CompletedAtUtc ?? j.Record.CreatedAtUtc)
            .Take(_jobs.Count - MaxRetainedJobs)
            .ToList();

        foreach (var job in removable)
            _jobs.TryRemove(job.Record.Id, out _);
    }

    private static CleanupProgressDto ToProgress(CleanupRecord r) => new()
    {
        CleanupId = r.Id,
        ScanId = r.ScanId,
        Status = r.Status,
        DriveName = r.DriveName,
        FilesRequested = r.FilesRequested,
        FilesProcessed = r.FilesProcessed,
        FilesSucceeded = r.FilesDeleted,
        FilesSkipped = r.FilesSkipped,
        FilesFailed = r.FilesFailed,
        BytesReclaimed = r.BytesReclaimed,
        BytesBefore = r.BytesBefore,
        BytesAfter = r.BytesAfter,
        UsedRecycleBin = r.UsedRecycleBin,
        StartedAtUtc = r.StartedAtUtc,
        CompletedAtUtc = r.CompletedAtUtc,
        Summary = r.Summary ?? r.Notes,
        ErrorMessage = r.ErrorMessage,
        Errors = r.CleanupErrors.ToList()
    };

    private sealed class CleanupJob
    {
        public CleanupJob(
            CleanupRecord record,
            List<CleanupItemRequest> items,
            Dictionary<string, string> normalizedPaths,
            CancellationTokenSource cts)
        {
            Record = record;
            Items = items;
            NormalizedPaths = normalizedPaths;
            Cts = cts;
        }

        public CleanupRecord Record { get; }
        public List<CleanupItemRequest> Items { get; }
        public Dictionary<string, string> NormalizedPaths { get; }
        public CancellationTokenSource Cts { get; }
        public Task? Task { get; set; }
        public object SyncRoot { get; } = new();
    }
}
