using MongoDB.Driver;
using SmartDiskCleanup.Core.Interfaces;
using SmartDiskCleanup.Core.Models;
using SmartDiskCleanup.Infrastructure.Data;

namespace SmartDiskCleanup.Infrastructure.Repositories;

public class MongoScanFindingsRepository : IScanFindingsRepository
{
    private readonly IMongoCollection<ScanFindingDocument> _collection;

    public MongoScanFindingsRepository(MongoDbContext context)
    {
        _collection = context.GetCollection<ScanFindingDocument>(MongoCollectionNames.ScanFindings);
    }

    public async Task<ScanFindingDocument?> GetByScanIdAsync(
        string scanId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(scanId)) return null;
        return await _collection
            .Find(Builders<ScanFindingDocument>.Filter.Eq(x => x.ScanId, scanId))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task SaveAsync(ScanFindingDocument document, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(document.Id))
            document.Id = MongoDB.Bson.ObjectId.GenerateNewId().ToString();
        document.UpdatedAtUtc = DateTime.UtcNow;
        if (document.CreatedAtUtc == default)
            document.CreatedAtUtc = document.UpdatedAtUtc;

        await _collection.ReplaceOneAsync(
            Builders<ScanFindingDocument>.Filter.Eq(x => x.ScanId, document.ScanId),
            document,
            new ReplaceOptions { IsUpsert = true },
            cancellationToken);
    }
}
