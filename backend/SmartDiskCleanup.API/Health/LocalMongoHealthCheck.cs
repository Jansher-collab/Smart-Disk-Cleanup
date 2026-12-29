using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Bson;
using MongoDB.Driver;
using SmartDiskCleanup.Infrastructure.Data;

namespace SmartDiskCleanup.API.Health;

/// <summary>
/// Reports whether the local MongoDB prerequisite is reachable so the desktop shell
/// can show an understandable startup error instead of an unresponsive app.
/// </summary>
public sealed class LocalMongoHealthCheck : IHealthCheck
{
    private readonly MongoDbContext _context;

    public LocalMongoHealthCheck(MongoDbContext context)
    {
        _context = context;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(2));
            await _context.Client.GetDatabase("admin")
                .RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1), cancellationToken: timeout.Token)
                .ConfigureAwait(false);
            return HealthCheckResult.Healthy("Local MongoDB is available.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return HealthCheckResult.Unhealthy(
                "Local MongoDB is unavailable. Start MongoDB on mongodb://localhost:27017 and retry.", ex);
        }
    }
}
