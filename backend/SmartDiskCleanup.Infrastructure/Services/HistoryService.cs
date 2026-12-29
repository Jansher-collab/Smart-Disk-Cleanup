using System.Text.RegularExpressions;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;
using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Interfaces;
using SmartDiskCleanup.Core.Models;
using SmartDiskCleanup.Infrastructure.Data;
using SmartDiskCleanup.Infrastructure.Helpers;

namespace SmartDiskCleanup.Infrastructure.Services;

/// <summary>
/// Searchable, filterable, sortable, paginated scan and cleanup history over persisted metadata.
/// Filtering, sorting, counting and paging execute in MongoDB so only the requested page is
/// deserialized into memory.
/// </summary>
public sealed class HistoryService : IHistoryService
{
    private readonly IScanHistoryRepository _scans;
    private readonly IScanFindingsRepository _findings;
    private readonly IRepository<CleanupRecord> _cleanups;
    private readonly MongoDbContext _context;

    public HistoryService(
        IScanHistoryRepository scans,
        IScanFindingsRepository findings,
        IRepository<CleanupRecord> cleanups,
        MongoDbContext context)
    {
        _scans = scans;
        _findings = findings;
        _cleanups = cleanups;
        _context = context;
    }

    public async Task<PagedResultDto<ScanHistoryItemDto>> GetScanHistoryAsync(
        string? search = null,
        string? scanType = null,
        string? status = null,
        string sortBy = "date",
        string sortDirection = "desc",
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var match = new BsonDocument();
        var term = search?.Trim();
        if (!string.IsNullOrWhiteSpace(term))
        {
            var regex = new BsonRegularExpression(Regex.Escape(term), "i");
            match["$or"] = new BsonArray(
            [
                new BsonDocument("Id", regex),
                new BsonDocument("ScanType", regex),
                new BsonDocument("Status", regex),
                new BsonDocument("Drive", regex),
                new BsonDocument("RootPath", regex),
                new BsonDocument("Summary", regex),
                new BsonDocument("ErrorMessage", regex)
            ]);
        }

        AddEnumFilter(match, "ScanType", scanType);
        AddEnumFilter(match, "Status", status);

        var descending = !string.Equals(sortDirection, "asc", StringComparison.OrdinalIgnoreCase);
        var dir = descending ? -1 : 1;
        var sort = sortBy?.ToLowerInvariant() switch
        {
            "duration" => new BsonDocument { ["HasDuration"] = descending ? 1 : -1, ["DurationMs"] = dir },
            "results" => new BsonDocument { ["ResultCount"] = dir, ["TotalBytesFlagged"] = dir },
            "type" => new BsonDocument { ["ScanType"] = dir, ["CreatedAtUtc"] = -1 },
            "status" => new BsonDocument { ["Status"] = dir, ["CreatedAtUtc"] = -1 },
            _ => new BsonDocument("EffectiveDateUtc", dir)
        };

        var collection = _context.GetCollection<ScanRecord>(MongoCollectionNames.ScanRecords);
        var (total, records) = await QueryPageAsync<ScanRecord>(collection, match, sort, page, pageSize, cancellationToken);
        return Paginate(records.Select(HistoryMapping.ToItem).ToList(), page, pageSize, total);
    }

    public async Task<ScanHistoryDetailDto?> GetScanDetailAsync(
        string scanId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(scanId)) return null;
        var record = await _scans.GetByIdAsync(scanId, cancellationToken);
        if (record is null) return null;

        ScanFindingDocument? doc = null;
        string? note = null;
        try
        {
            doc = await _findings.GetByScanIdAsync(record.Id, cancellationToken);
        }
        catch (Exception ex)
        {
            _ = ex;
            note = "Findings could not be loaded. Check that local MongoDB is running.";
        }

        if (doc is null && record.Status != "Completed" && record.ScanType != "Drive")
            note ??= "No findings were persisted for this scan (it may be incomplete, cancelled, or failed).";

        FindingsResultDto? findings = doc is null ? null : new FindingsResultDto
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

        return new ScanHistoryDetailDto
        {
            Item = HistoryMapping.ToItem(record),
            Scan = ScanProgressDto.FromRecord(record),
            Findings = findings,
            DataAvailabilityNote = note
        };
    }

    public async Task<PagedResultDto<CleanupHistoryItemDto>> GetCleanupHistoryAsync(
        string? search = null,
        string? status = null,
        string sortBy = "date",
        string sortDirection = "desc",
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var match = new BsonDocument();
        var term = search?.Trim();
        if (!string.IsNullOrWhiteSpace(term))
        {
            var regex = new BsonRegularExpression(Regex.Escape(term), "i");
            match["$or"] = new BsonArray(
            [
                new BsonDocument("Id", regex),
                new BsonDocument("ScanId", regex),
                new BsonDocument("Status", regex),
                new BsonDocument("DriveName", regex),
                new BsonDocument("Summary", regex),
                new BsonDocument("ErrorMessage", regex),
                new BsonDocument("CleanupErrors", new BsonDocument("$elemMatch", new BsonDocument("$regex", regex)))
            ]);
        }

        AddEnumFilter(match, "Status", status);

        var descending = !string.Equals(sortDirection, "asc", StringComparison.OrdinalIgnoreCase);
        var dir = descending ? -1 : 1;
        var sort = sortBy?.ToLowerInvariant() switch
        {
            "size" => new BsonDocument("BytesReclaimed", dir),
            "files" => new BsonDocument("FilesDeleted", dir),
            "status" => new BsonDocument { ["Status"] = dir, ["CreatedAtUtc"] = -1 },
            _ => new BsonDocument("EffectiveDateUtc", dir)
        };

        var collection = _context.GetCollection<CleanupRecord>(MongoCollectionNames.CleanupRecords);
        var (total, records) = await QueryPageAsync<CleanupRecord>(collection, match, sort, page, pageSize, cancellationToken);
        return Paginate(records.Select(HistoryMapping.ToItem).ToList(), page, pageSize, total);
    }

    public async Task<CleanupHistoryDetailDto?> GetCleanupDetailAsync(
        string cleanupId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(cleanupId)) return null;
        var record = await _cleanups.GetByIdAsync(cleanupId, cancellationToken);
        if (record is null) return null;

        string? note;
        if (record.BytesBefore <= 0 || record.BytesAfter <= 0)
            note = "Before/after free space was not reliably recorded for this operation; only recycled file size is reported.";
        else
            note = "Recycled file size is the size of files verified moved to the Recycle Bin; free space may not increase until the Recycle Bin is emptied.";

        return new CleanupHistoryDetailDto
        {
            Item = HistoryMapping.ToItem(record),
            ErrorSamples = record.CleanupErrors.ToList(),
            Notes = record.Notes,
            DataAvailabilityNote = note
        };
    }

    private static async Task<(int Total, IReadOnlyList<T> Records)> QueryPageAsync<T>(
        IMongoCollection<T> collection,
        BsonDocument match,
        BsonDocument sort,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var safePageSize = Math.Clamp(pageSize, 1, 100);
        var safePage = Math.Max(1, page);

        var pipeline = new List<BsonDocument>
        {
            new BsonDocument("$match", match),
            new BsonDocument("$addFields", new BsonDocument
            {
                { "EffectiveDateUtc", new BsonDocument("$ifNull", Arr("$StartedAtUtc", "$CreatedAtUtc")) },
                { "DurationMs", new BsonDocument("$cond", Arr(
                    new BsonDocument("$and", Arr(
                        new BsonDocument("$ne", Arr("$StartedAtUtc", BsonNull.Value)),
                        new BsonDocument("$ne", Arr("$CompletedAtUtc", BsonNull.Value)),
                        new BsonDocument("$gte", Arr("$CompletedAtUtc", "$StartedAtUtc")))),
                    new BsonDocument("$subtract", Arr("$CompletedAtUtc", "$StartedAtUtc")),
                    BsonNull.Value)) },
                { "HasDuration", new BsonDocument("$cond", Arr(
                    new BsonDocument("$eq", Arr("$DurationMs", BsonNull.Value)),
                    0,
                    1)) }
            }),
            new BsonDocument("$facet", new BsonDocument
            {
                { "total", new BsonArray { new BsonDocument("$count", "count") } },
                { "items", new BsonArray
                    {
                        new BsonDocument("$sort", sort),
                        new BsonDocument("$skip", (safePage - 1) * safePageSize),
                        new BsonDocument("$limit", safePageSize),
                        new BsonDocument("$unset", Arr("EffectiveDateUtc", "DurationMs", "HasDuration"))
                    } }
            })
        };

        using var cursor = await collection.AggregateAsync<BsonDocument>(pipeline, cancellationToken: cancellationToken);
        var facet = await cursor.FirstOrDefaultAsync(cancellationToken);
        if (facet is null || !facet.Contains("total") || !facet.Contains("items"))
            return (0, []);

        var totalArray = facet["total"].AsBsonArray;
        var total = totalArray.Count > 0 ? totalArray[0].AsBsonDocument["count"].ToInt32() : 0;
        var totalPages = total == 0 ? 0 : (int)Math.Ceiling(total / (double)safePageSize);
        var effectivePage = totalPages == 0 ? 1 : Math.Clamp(safePage, 1, totalPages);
        if (effectivePage != safePage)
        {
            // Page was clamped after counting; fetch the clamped page so results are consistent.
            return await QueryPageAsync(collection, match, sort, effectivePage, safePageSize, cancellationToken);
        }

        var records = facet["items"].AsBsonArray
            .Select(item => BsonSerializer.Deserialize<T>(item.AsBsonDocument))
            .ToList();
        return (total, records);
    }

    private static BsonArray Arr(params BsonValue[] values) => new(values);

    private static void AddEnumFilter(BsonDocument match, string field, string? value)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            string.Equals(value.Trim(), "All", StringComparison.OrdinalIgnoreCase))
            return;

        // Canonical enum values are stored verbatim; equality uses the existing compound indexes.
        match[field] = value.Trim();
    }

    private static PagedResultDto<T> Paginate<T>(IReadOnlyList<T> items, int page, int pageSize, int? totalOverride = null)
    {
        var safePageSize = Math.Clamp(pageSize, 1, 100);
        var total = totalOverride ?? items.Count;
        var totalPages = total == 0 ? 0 : (int)Math.Ceiling(total / (double)safePageSize);
        var safePage = totalPages == 0 ? 1 : Math.Clamp(page, 1, totalPages);

        return new PagedResultDto<T>
        {
            Items = items,
            Page = safePage,
            PageSize = safePageSize,
            TotalCount = total,
            TotalPages = totalPages
        };
    }
}
