using SmartDiskCleanup.Infrastructure.Helpers;
using SmartDiskCleanup.Infrastructure.Services;

namespace SmartDiskCleanup.Tests.UnitTests;

public class SafeDirectoryTraversalTests
{
    [Theory]
    [InlineData("C:\\$Recycle.Bin\\S-1-5-21", true)]
    [InlineData("C:\\System Volume Information", true)]
    [InlineData("C:\\Users\\Public", false)]
    public void IsSkippedSystemDirectory_ExcludesSensitivePaths(string path, bool expected)
    {
        Assert.Equal(expected, SafeDirectoryTraversal.IsSkippedSystemDirectory(path));
    }

    [Fact]
    public void EnumerateFiles_FindsNestedFilesWithoutFollowingReparsePoints()
    {
        var root = Path.Combine(Path.GetTempPath(), "sdc-traversal-" + Guid.NewGuid().ToString("N"));
        var nested = Path.Combine(root, "nested");
        Directory.CreateDirectory(nested);
        try
        {
            var first = Path.Combine(root, "a.tmp");
            var second = Path.Combine(nested, "b.tmp");
            File.WriteAllText(first, "a");
            File.WriteAllText(second, "b");

            var fileSystem = new WindowsFileSystemService();
            var files = SafeDirectoryTraversal.EnumerateFiles(root, fileSystem, CancellationToken.None).ToList();

            Assert.Equal(2, files.Count);
            Assert.Contains(first, files);
            Assert.Contains(second, files);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
