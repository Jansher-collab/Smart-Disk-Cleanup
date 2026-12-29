using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using SmartDiskCleanup.Core.Models;

namespace SmartDiskCleanup.Infrastructure.Data;

public class MongoDbInitializer : IHostedService
{
    private readonly MongoDbContext _context;
    private readonly ILogger<MongoDbInitializer> _logger;

    public MongoDbInitializer(MongoDbContext context, ILogger<MongoDbInitializer> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            var scans = _context.GetCollection<ScanRecord>(MongoCollectionNames.ScanRecords);
            await scans.Indexes.CreateManyAsync(
            [
                new CreateIndexModel<ScanRecord>(
                    Builders<ScanRecord>.IndexKeys.Descending(x => x.CreatedAtUtc),
                    new CreateIndexOptions { Name = "idx_scan_records_created_desc" }),
                new CreateIndexModel<ScanRecord>(
                    Builders<ScanRecord>.IndexKeys.Combine(
                        Builders<ScanRecord>.IndexKeys.Ascending(x => x.ScanType),
                        Builders<ScanRecord>.IndexKeys.Descending(x => x.CreatedAtUtc)),
                    new CreateIndexOptions { Name = "idx_scan_records_type_created_desc" }),
                new CreateIndexModel<ScanRecord>(
                    Builders<ScanRecord>.IndexKeys.Combine(
                        Builders<ScanRecord>.IndexKeys.Ascending(x => x.Status),
                        Builders<ScanRecord>.IndexKeys.Descending(x => x.CreatedAtUtc)),
                    new CreateIndexOptions { Name = "idx_scan_records_status_created_desc" })
            ], cancellationToken: cancellationToken);

            var cleanups = _context.GetCollection<CleanupRecord>(MongoCollectionNames.CleanupRecords);
            await cleanups.Indexes.CreateManyAsync(
            [
                new CreateIndexModel<CleanupRecord>(
                    Builders<CleanupRecord>.IndexKeys.Descending(x => x.CreatedAtUtc),
                    new CreateIndexOptions { Name = "idx_cleanup_records_created_desc" }),
                new CreateIndexModel<CleanupRecord>(
                    Builders<CleanupRecord>.IndexKeys.Combine(
                        Builders<CleanupRecord>.IndexKeys.Ascending(x => x.Status),
                        Builders<CleanupRecord>.IndexKeys.Descending(x => x.CreatedAtUtc)),
                    new CreateIndexOptions { Name = "idx_cleanup_records_status_created_desc" })
            ], cancellationToken: cancellationToken);

            var settings = _context.GetCollection<AppSettingsDocument>(MongoCollectionNames.AppSettings);
            await settings.Indexes.CreateOneAsync(
                new CreateIndexModel<AppSettingsDocument>(
                    Builders<AppSettingsDocument>.IndexKeys.Ascending(x => x.Key),
                    new CreateIndexOptions { Name = "idx_app_settings_key_unique", Unique = true }),
                cancellationToken: cancellationToken);

            var findings = _context.GetCollection<ScanFindingDocument>(MongoCollectionNames.ScanFindings);
            await findings.Indexes.CreateOneAsync(
                new CreateIndexModel<ScanFindingDocument>(
                    Builders<ScanFindingDocument>.IndexKeys.Ascending(x => x.ScanId),
                    new CreateIndexOptions { Name = "idx_scan_findings_scan_id", Unique = true }),
                cancellationToken: cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Keep the app usable if MongoDB is temporarily unavailable; scans will log persistence errors.
            _logger.LogWarning(ex, "Could not initialize MongoDB indexes. Is local MongoDB running at mongodb://localhost:27017?");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
