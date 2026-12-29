using SmartDiskCleanup.Infrastructure.Helpers;

namespace SmartDiskCleanup.Tests.UnitTests;

public class TemporaryFileRulesTests
{
    [Theory]
    [InlineData("C:\\Temp\\scratch.tmp", true)]
    [InlineData("C:\\Temp\\browser.crdownload", true)]
    [InlineData("C:\\Temp\\~$report.docx", true)]
    [InlineData("C:\\Temp\\cache.cache", true)]
    [InlineData("C:\\Temp\\report.pdf", false)]
    public void IsTemporaryCandidate_AppliesExtensionAndNameRules(string path, bool expected)
    {
        Assert.Equal(expected, TemporaryFileRules.IsTemporaryCandidate(path));
    }

    [Fact]
    public void GetTempLocations_ReturnsAllowlistedDirectories()
    {
        var locations = TemporaryFileRules.GetTempLocations();
        Assert.NotEmpty(locations);
        Assert.Contains(locations, l => l.Name == "Windows Temp");
        Assert.All(locations, l => Assert.False(string.IsNullOrWhiteSpace(l.Path)));
    }
}
