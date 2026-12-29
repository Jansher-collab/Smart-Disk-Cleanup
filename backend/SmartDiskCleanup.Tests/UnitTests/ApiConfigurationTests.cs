using SmartDiskCleanup.API.Configuration;

namespace SmartDiskCleanup.Tests.UnitTests;

public class ApiConfigurationTests
{
    [Theory]
    [InlineData("http://localhost:5173", true)]
    [InlineData("http://127.0.0.1:5173", true)]
    [InlineData("null", true)]
    [InlineData("http://evil.example.com", false)]
    [InlineData("https://localhost:5173", false)]
    [InlineData("http://localhost:5173.evil.example.com", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsAllowedOrigin_OnlyPermitsLocalOriginsAndPackagedFileOrigin(string? origin, bool expected)
    {
        Assert.Equal(expected, ApiConfiguration.IsAllowedOrigin(origin));
    }
}
