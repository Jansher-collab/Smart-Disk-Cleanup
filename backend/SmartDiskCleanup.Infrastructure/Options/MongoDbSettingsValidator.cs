using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace SmartDiskCleanup.Infrastructure.Options;

public class MongoDbSettingsValidator : IValidateOptions<MongoDbSettings>
{
    public ValidateOptionsResult Validate(string? name, MongoDbSettings options)
    {
        if (options is null)
            return ValidateOptionsResult.Fail("MongoDB configuration section is missing.");

        var failures = new List<string>();
        if (string.IsNullOrWhiteSpace(options.ConnectionString))
            failures.Add("MongoDB:ConnectionString is required.");
        if (string.IsNullOrWhiteSpace(options.DatabaseName))
            failures.Add("MongoDB:DatabaseName is required.");

        // Strict local-only check: parse the connection string and require every host to be loopback.
        if (!string.IsNullOrWhiteSpace(options.ConnectionString))
        {
            try
            {
                var url = new MongoUrl(options.ConnectionString);
                var servers = url.Servers.ToList();
                if (servers.Count == 0 || servers.Any(s => !IsLoopback(s.Host)))
                {
                    failures.Add("MongoDB:ConnectionString must point only to a local MongoDB instance (localhost/127.0.0.1/::1) for this local-first app.");
                }
            }
            catch (Exception)
            {
                failures.Add("MongoDB:ConnectionString is not a valid MongoDB connection string.");
            }
        }

        return failures.Count > 0
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }

    private static bool IsLoopback(string host) =>
        string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(host, "127.0.0.1", StringComparison.Ordinal) ||
        string.Equals(host, "::1", StringComparison.Ordinal) ||
        string.Equals(host, "[::1]", StringComparison.Ordinal);
}
