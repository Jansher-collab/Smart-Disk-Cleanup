using MongoDB.Driver;
using SmartDiskCleanup.Core.Interfaces;
using SmartDiskCleanup.Core.Models;
using SmartDiskCleanup.Infrastructure.Data;

namespace SmartDiskCleanup.Infrastructure.Repositories;

public class MongoScanHistoryRepository : MongoRepository<ScanRecord>, IScanHistoryRepository
{
    public MongoScanHistoryRepository(MongoDbContext context)
        : base(context, MongoCollectionNames.ScanRecords)
    {
    }

    public async Task<IReadOnlyList<ScanRecord>> GetRecentAsync(int limit, CancellationToken cancellationToken = default)
    {
        return await Collection.Find(Builders<ScanRecord>.Filter.Empty)
            .SortByDescending(x => x.CreatedAtUtc)
            .Limit(limit)
            .ToListAsync(cancellationToken);
    }
}
