using System.Collections.Concurrent;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Enums;
using SmartDiskCleanup.Core.Interfaces;
using SmartDiskCleanup.Core.Models;
using SmartDiskCleanup.Infrastructure.Helpers;

namespace SmartDiskCleanup.Infrastructure.Services;

/// <summary>
/// Shared background job lifecycle, cancellation, progress, and persistence for Phase 3 scanners.
/// </summary>
public abstract class FindingScanServiceBase : IFindingScanService, IHostedService
{
    protected const int MaxRecordedErrors = 25;
    private const int MaxRetainedJobs = 50;

    protected readonly IFileSystemService FileSystem;
    protected readonly IScanHistoryRepository History;
    protected readonly IScanFindingsRepository Findings;
    protected readonly ILogger Logger;
    private readonly IHostApplicationLifetime _lifetime;
    private readonly ConcurrentDictionary<string, FindingJob> _jobs = new();

    protected FindingScanServiceBase(
        IFileSystemService fileSystem,
        IScanHistoryRepository history,
        IScanFindingsRepository findings,
        ILogger logger,
        IHostApplicationLifetime lifetime)
    {
        FileSystem = fileSystem;
        History = history;
        Findings = findings;
        Logger = logger;
        _lifetime = lifetime;
    }

    public abstract string ScanType { get; }

    protected async Task<ScanProgressDto> StartScanCoreAsync(
        ScanRecord record,
        Func<FindingJob, Task<FindingsResultDto>> executor,
        CancellationToken cancellationToken)
    {
        record.Id = ObjectId.GenerateNewId().ToString();
        record.ScanType = ScanType;
        record.Status = ScanStatus.Pending.ToString();
        var now = DateTime.UtcNow;
        record.StartedAtUtc = now;
        record.CreatedAtUtc = now;
        record.UpdatedAtUtc = now;

        // Background work must outlive the initiating HTTP request; only app shutdown cancels it.
        var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.ApplicationStopping);
        var job = new FindingJob(record, linkedCts, executor);
        _jobs[record.Id] = job;
        TrimJobs();

        try
        {
            await PersistHistoryAsync(record, isNew: true, CancellationToken.None);
            job.Task = Task.Run(() => RunJobAsync(job));
        }
        catch
        {
            _jobs.TryRemove(record.Id, out _);
            linkedCts.Dispose();
            throw;
        }

        lock (job.SyncRoot)
        {
            return ScanProgressDto.FromRecord(record);
        }
    }

    public async Task<ScanProgressDto?> GetProgressAsync(
        string scanId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(scanId)) return null;

        if (_jobs.TryGetValue(scanId, out var job))
        {
            lock (job.SyncRoot)
            {
                return ScanProgressDto.FromRecord(job.Record);
            }
        }

        try
        {
            var record = await History.GetByIdAsync(scanId, cancellationToken);
            return record is not null && string.Equals(record.ScanType, ScanType, StringComparison.OrdinalIgnoreCase)
                ? ScanProgressDto.FromRecord(record)
                : null;
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Could not load {ScanType} scan {ScanId} from history.", ScanType, scanId);
            return null;
        }
    }

    public async Task<FindingsResultDto?> GetResultsAsync(
        string scanId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(scanId)) return null;

        if (_jobs.TryGetValue(scanId, out var job) && job.Result is not null)
            return ToDto(job.Result);

        try
        {
            var doc = await Findings.GetByScanIdAsync(scanId, cancellationToken);
            return doc is not null && string.Equals(doc.ScanType, ScanType, StringComparison.OrdinalIgnoreCase)
                ? ToDto(doc)
                : null;
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Could not load {ScanType} findings for {ScanId}.", ScanType, scanId);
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

    private async Task RunJobAsync(FindingJob job)
    {
        var record = job.Record;
        lock (job.SyncRoot)
        {
            record.Status = ScanStatus.Running.ToString();
            record.Summary = "Scan in progress";
        }

        try
        {
            var result = await job.Executor(job);
            job.Cts.Token.ThrowIfCancellationRequested();

            lock (job.SyncRoot)
            {
                job.Result = result;
                record.Status = ScanStatus.Completed.ToString();
                record.CompletedAtUtc = DateTime.UtcNow;
                record.UpdatedAtUtc = DateTime.UtcNow;
                record.Summary = result.Summary;
            }
        }
        catch (OperationCanceledException)
        {
            lock (job.SyncRoot)
            {
                record.Status = ScanStatus.Cancelled.ToString();
                record.CompletedAtUtc = DateTime.UtcNow;
                record.UpdatedAtUtc = DateTime.UtcNow;
                record.Summary = $"Scan cancelled after {record.TotalFilesScanned:N0} files.";
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "{ScanType} scan {ScanId} failed.", ScanType, record.Id);
            lock (job.SyncRoot)
            {
                record.Status = ScanStatus.Failed.ToString();
                record.CompletedAtUtc = DateTime.UtcNow;
                record.UpdatedAtUtc = DateTime.UtcNow;
                record.ErrorMessage = $"Scan failed ({ex.GetType().Name}). Details are logged locally.";
                record.Summary = "Scan failed.";
            }
        }
        finally
        {
            FindingsResultDto? resultToPersist;
            lock (job.SyncRoot)
            {
                resultToPersist = job.Result;
            }

            if (resultToPersist is not null)
                await PersistFindingsAsync(record.Id, resultToPersist);

            lock (job.SyncRoot)
            {
                try { job.Cts.Dispose(); } catch { /* ignore */ }
            }
            await PersistHistoryAsync(record, isNew: false, CancellationToken.None);
        }
    }

    protected static void RecordError(FindingJob job, string path, Exception ex)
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

    protected static void RecordSkippedNote(FindingJob job, string note)
    {
        lock (job.SyncRoot)
        {
            job.Record.ErrorCount++;
            if (job.Record.ScanErrors.Count < MaxRecordedErrors)
                job.Record.ScanErrors.Add(note);
        }
    }

    protected static void IncrementScanned(FindingJob job, long bytes)
    {
        lock (job.SyncRoot)
        {
            job.Record.TotalFilesScanned++;
            job.Record.TotalBytesScanned += bytes;
            job.Record.UpdatedAtUtc = DateTime.UtcNow;
        }
    }

    protected static void IncrementDirectories(FindingJob job)
    {
        lock (job.SyncRoot)
        {
            job.Record.DirectoriesScanned++;
            job.Record.UpdatedAtUtc = DateTime.UtcNow;
        }
    }

    protected static void ApplyFindingTotals(FindingJob job, FindingsResultDto result)
    {
        lock (job.SyncRoot)
        {
            job.Record.ResultCount = result.TotalResultCount;
            job.Record.TotalBytesFlagged = result.TotalFlaggedBytes;
            job.Result = result;
        }
    }

    private async Task PersistHistoryAsync(ScanRecord record, bool isNew, CancellationToken cancellationToken)
    {
        try
        {
            if (isNew)
                await History.InsertAsync(record, cancellationToken);
            else
                await History.ReplaceAsync(record, cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            Logger.LogWarning(ex, "Could not persist {ScanType} scan metadata for {ScanId} to MongoDB.",
                ScanType, record.Id);
        }
    }

    private async Task PersistFindingsAsync(string scanId, FindingsResultDto result)
    {
        try
        {
            await Findings.SaveAsync(new ScanFindingDocument
            {
                ScanId = scanId,
                ScanType = ScanType,
                TotalFlaggedBytes = result.TotalFlaggedBytes,
                TotalResultCount = result.TotalResultCount,
                Truncated = result.Truncated,
                Summary = result.Summary,
                Entries = result.Entries.ToList(),
                DuplicateGroups = result.DuplicateGroups.ToList(),
                CategoryStats = result.CategoryStats.ToList()
            }, CancellationToken.None);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Could not persist {ScanType} findings for {ScanId} to MongoDB.", ScanType, scanId);
        }
    }

    private void TrimJobs()
    {
        if (_jobs.Count <= MaxRetainedJobs) return;

        // Remove the oldest completed jobs first, keeping room for active ones.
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

    private static FindingsResultDto ToDto(ScanFindingDocument doc) => new()
    {
        ScanId = doc.ScanId,
        ScanType = doc.ScanType,
        TotalFlaggedBytes = doc.TotalFlaggedBytes,
        TotalResultCount = doc.TotalResultCount,
        Truncated = doc.Truncated,
        Summary = doc.Summary,
        Entries = doc.Entries.ToList(),
        DuplicateGroups = doc.DuplicateGroups.ToList(),
        CategoryStats = doc.CategoryStats.ToList()
    };

    private static FindingsResultDto ToDto(FindingsResultDto result) => new()
    {
        ScanId = result.ScanId,
        ScanType = result.ScanType,
        TotalFlaggedBytes = result.TotalFlaggedBytes,
        TotalResultCount = result.TotalResultCount,
        Truncated = result.Truncated,
        Entries = result.Entries.ToList(),
        DuplicateGroups = result.DuplicateGroups.ToList(),
        CategoryStats = result.CategoryStats.ToList(),
        Summary = result.Summary
    };

    protected sealed class FindingJob
    {
        public FindingJob(ScanRecord record, CancellationTokenSource cts, Func<FindingJob, Task<FindingsResultDto>> executor)
        {
            Record = record;
            Cts = cts;
            Executor = executor;
        }

        public ScanRecord Record { get; }
        public CancellationTokenSource Cts { get; }
        public Func<FindingJob, Task<FindingsResultDto>> Executor { get; }
        public FindingsResultDto? Result { get; set; }
        public Task? Task { get; set; }
        public object SyncRoot { get; } = new();
    }
}
