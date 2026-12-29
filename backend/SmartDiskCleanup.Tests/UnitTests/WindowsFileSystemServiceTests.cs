using SmartDiskCleanup.Infrastructure.Services;

namespace SmartDiskCleanup.Tests.UnitTests;

public class WindowsFileSystemServiceTests
{
    private readonly WindowsFileSystemService _service = new();

    [Fact]
    public void IsProtectedPath_ReturnsTrue_ForWindowsDirectory()
    {
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        Assert.False(string.IsNullOrWhiteSpace(windows));

        var path = Path.Combine(windows, "System32");
        Assert.True(_service.IsProtectedPath(path));
    }

    [Fact]
    public void IsProtectedPath_ReturnsFalse_ForUserTempSubfolder()
    {
        var temp = Path.GetTempPath();
        var candidate = Path.Combine(temp, "SmartDiskCleanupTests");
        Assert.False(_service.IsProtectedPath(candidate));
    }

    [Fact]
    public void NormalizePath_Throws_ForEmptyPath()
    {
        Assert.Throws<ArgumentException>(() => _service.NormalizePath(" "));
    }
}
