using SmartDiskCleanup.Core.Enums;
using SmartDiskCleanup.Infrastructure.Helpers;

namespace SmartDiskCleanup.Tests.UnitTests;

public class FileExtensionClassifierTests
{
    [Theory]
    [InlineData("report.pdf", FileCategory.Document)]
    [InlineData("photo.JPG", FileCategory.Image)]
    [InlineData("clip.mp4", FileCategory.Video)]
    [InlineData("song.flac", FileCategory.Audio)]
    [InlineData("backup.zip", FileCategory.Archive)]
    [InlineData("setup.exe", FileCategory.Application)]
    [InlineData("temp.tmp", FileCategory.Temporary)]
    [InlineData("README", FileCategory.Other)]
    public void Classify_ReturnsExpectedCategory(string fileName, FileCategory expected)
    {
        Assert.Equal(expected, FileExtensionClassifier.Classify(fileName));
    }
}
