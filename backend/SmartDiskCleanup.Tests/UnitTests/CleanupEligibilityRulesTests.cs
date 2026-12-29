using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Enums;
using SmartDiskCleanup.Infrastructure.Helpers;
using SmartDiskCleanup.Infrastructure.Services;

namespace SmartDiskCleanup.Tests.UnitTests;

public class CleanupEligibilityRulesTests
{
    private readonly WindowsFileSystemService _fileSystem = new();

    [Theory]
    [InlineData(@"C:\Users\Public\..\Windows\System32\config.tmp")]
    [InlineData(@"C:\Temp\..\..\Windows\notepad.exe")]
    [InlineData(@"\\server\share\file.tmp")]
    [InlineData("relative.tmp")]
    [InlineData(@"C:\Temp\file*.tmp")]
    [InlineData(@"C:\")]
    public void Evaluate_RejectsUnsafePaths(string path)
    {
        var result = CleanupEligibilityRules.Evaluate(path, _fileSystem, out var reason, out _);

        Assert.Equal(CleanupEligibility.Ineligible, result);
        Assert.False(string.IsNullOrWhiteSpace(reason));
    }

    [Fact]
    public void Evaluate_RejectsProtectedPaths()
    {
        var windowsRoot = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var result = CleanupEligibilityRules.Evaluate(
            Path.Combine(windowsRoot, "Temp", "scratch.tmp"), _fileSystem, out var reason, out _);

        Assert.Equal(CleanupEligibility.Protected, result);
        Assert.Contains("Protected", reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void GetCleanupTempRoots_ExcludesProtectedWindowsTemp()
    {
        var roots = CleanupEligibilityRules.GetCleanupTempRoots(_fileSystem);
        Assert.All(roots, root => Assert.False(_fileSystem.IsProtectedPath(root)));
    }

    [Fact]
    public void Evaluate_ClassifiesTempFileAndChangedMetadata()
    {
        var root = CleanupEligibilityRules.GetCleanupTempRoots(_fileSystem).FirstOrDefault();
        Assert.False(string.IsNullOrWhiteSpace(root));

        var tempFile = Path.Combine(root!, $"sdc-cleanup-test-{Guid.NewGuid():N}.tmp");
        var nonTempFile = Path.Combine(root!, $"sdc-cleanup-test-{Guid.NewGuid():N}.pdf");
        File.WriteAllText(tempFile, "temporary payload");
        File.WriteAllText(nonTempFile, "document payload");

        try
        {
            var info = new FileInfo(tempFile);
            var expected = new CleanupItemRequest
            {
                Path = tempFile,
                ExpectedSizeBytes = info.Length,
                ExpectedModifiedAtUtc = info.LastWriteTimeUtc
            };

            Assert.Equal(CleanupEligibility.Eligible,
                CleanupEligibilityRules.Evaluate(tempFile, _fileSystem, out _, out _));
            Assert.True(CleanupEligibilityRules.MatchesScannedMetadata(info, expected));

            var changed = new CleanupItemRequest
            {
                Path = tempFile,
                ExpectedSizeBytes = info.Length + 1,
                ExpectedModifiedAtUtc = info.LastWriteTimeUtc
            };
            Assert.False(CleanupEligibilityRules.MatchesScannedMetadata(info, changed));

            Assert.Equal(CleanupEligibility.Ineligible,
                CleanupEligibilityRules.Evaluate(nonTempFile, _fileSystem, out _, out _));
            Assert.Equal(CleanupEligibility.Ineligible,
                CleanupEligibilityRules.Evaluate(root!, _fileSystem, out _, out _));
        }
        finally
        {
            File.Delete(tempFile);
            File.Delete(nonTempFile);
        }
    }

    [Fact]
    public void Evaluate_RejectsFileInsideJunctionParent()
    {
        var root = CleanupEligibilityRules.GetCleanupTempRoots(_fileSystem).FirstOrDefault();
        Assert.False(string.IsNullOrWhiteSpace(root));

        var runId = Guid.NewGuid().ToString("N");
        var targetDir = Path.Combine(root!, $"sdc-junction-target-{runId}");
        var junctionDir = Path.Combine(root!, $"sdc-junction-link-{runId}");
        Directory.CreateDirectory(targetDir);
        var redirectedFile = Path.Combine(targetDir, $"sdc-{runId}.tmp");
        File.WriteAllText(redirectedFile, "disposable junction payload");

        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{junctionDir}\" \"{targetDir}\"")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using var proc = System.Diagnostics.Process.Start(psi);
            proc!.WaitForExit(10000);
            Assert.Equal(0, proc.ExitCode);

            var candidate = Path.Combine(junctionDir, Path.GetFileName(redirectedFile));
            var result = CleanupEligibilityRules.Evaluate(candidate, _fileSystem, out var reason, out _);
            Assert.Equal(CleanupEligibility.Ineligible, result);
            Assert.Contains("Reparse point", reason, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            // Delete the junction without following it, then remove the disposable target directory.
            if (Directory.Exists(junctionDir))
                Directory.Delete(junctionDir, false);
            if (Directory.Exists(targetDir))
                Directory.Delete(targetDir, true);
        }
    }
}
