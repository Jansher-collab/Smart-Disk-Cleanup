using SmartDiskCleanup.Infrastructure.Options;

namespace SmartDiskCleanup.Tests.UnitTests;

public class MongoDbSettingsValidatorTests
{
    private readonly MongoDbSettingsValidator _validator = new();

    [Fact]
    public void Validate_ReturnsSuccess_ForLocalhostConfig()
    {
        var settings = new MongoDbSettings
        {
            ConnectionString = "mongodb://localhost:27017",
            DatabaseName = "SmartDiskCleanupDB"
        };

        var result = _validator.Validate(null, settings);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void Validate_Fails_WhenConnectionStringMissing()
    {
        var settings = new MongoDbSettings
        {
            ConnectionString = "",
            DatabaseName = "SmartDiskCleanupDB"
        };

        var result = _validator.Validate(null, settings);

        Assert.True(result.Failed);
        Assert.Contains("ConnectionString", result.FailureMessage);
    }

    [Fact]
    public void Validate_Fails_WhenDatabaseNameMissing()
    {
        var settings = new MongoDbSettings
        {
            ConnectionString = "mongodb://localhost:27017",
            DatabaseName = " "
        };

        var result = _validator.Validate(null, settings);

        Assert.True(result.Failed);
        Assert.Contains("DatabaseName", result.FailureMessage);
    }

    [Fact]
    public void Validate_Fails_ForNonLocalConnectionString()
    {
        var settings = new MongoDbSettings
        {
            ConnectionString = "mongodb://example.com:27017",
            DatabaseName = "SmartDiskCleanupDB"
        };

        var result = _validator.Validate(null, settings);

        Assert.True(result.Failed);
        Assert.Contains("local MongoDB", result.FailureMessage);
    }

    [Theory]
    [InlineData("mongodb://localhost:27017,example.com:27017")]
    [InlineData("mongodb://[::1]:27017,10.0.0.5:27017")]
    public void Validate_Fails_WhenAnyServerIsNotLoopback(string connectionString)
    {
        var result = _validator.Validate(null, new MongoDbSettings
        {
            ConnectionString = connectionString,
            DatabaseName = "SmartDiskCleanupDB"
        });

        Assert.True(result.Failed);
        Assert.Contains("local MongoDB", result.FailureMessage);
    }

    [Fact]
    public void Validate_AcceptsLoopbackIpv6()
    {
        var result = _validator.Validate(null, new MongoDbSettings
        {
            ConnectionString = "mongodb://[::1]:27017",
            DatabaseName = "SmartDiskCleanupDB"
        });

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void Validate_Fails_ForMalformedConnectionString()
    {
        var result = _validator.Validate(null, new MongoDbSettings
        {
            ConnectionString = "not-a-mongo-url",
            DatabaseName = "SmartDiskCleanupDB"
        });

        Assert.True(result.Failed);
    }
}
