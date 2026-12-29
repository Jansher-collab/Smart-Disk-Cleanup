using Microsoft.Extensions.Options;
using MongoDB.Driver;
using SmartDiskCleanup.Infrastructure.Options;

namespace SmartDiskCleanup.Infrastructure.Data;

public class MongoDbContext
{
    public IMongoClient Client { get; }
    public IMongoDatabase Database { get; }

    public MongoDbContext(IOptions<MongoDbSettings> options)
    {
        var settings = options.Value ?? throw new ArgumentNullException(nameof(options));
        if (string.IsNullOrWhiteSpace(settings.ConnectionString))
            throw new InvalidOperationException("MongoDB ConnectionString is not configured.");
        if (string.IsNullOrWhiteSpace(settings.DatabaseName))
            throw new InvalidOperationException("MongoDB DatabaseName is not configured.");

        var clientSettings = MongoClientSettings.FromConnectionString(settings.ConnectionString);
        // Short timeouts keep local startup responsive when MongoDB is unavailable.
        clientSettings.ServerSelectionTimeout = TimeSpan.FromSeconds(2);
        clientSettings.ConnectTimeout = TimeSpan.FromSeconds(2);
        Client = new MongoClient(clientSettings);
        Database = Client.GetDatabase(settings.DatabaseName);
    }

    public IMongoCollection<T> GetCollection<T>(string name) => Database.GetCollection<T>(name);
}
