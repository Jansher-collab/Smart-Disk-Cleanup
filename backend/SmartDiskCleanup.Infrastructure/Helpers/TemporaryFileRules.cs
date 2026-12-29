using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Enums;

namespace SmartDiskCleanup.Infrastructure.Helpers;

public static class TemporaryFileRules
{
    private static readonly HashSet<string> TemporaryExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".tmp", ".temp", ".cache", ".log", ".etl", ".chk", ".dmp",
        ".part", ".crdownload", ".download", ".swp", ".pid", ".old", ".bak", ".temp~"
    };

    public static bool IsTemporaryCandidate(string path)
    {
        var name = Path.GetFileName(path);
        if (string.IsNullOrWhiteSpace(name)) return false;

        var ext = Path.GetExtension(name);
        if (TemporaryExtensions.Contains(ext)) return true;
        if (FileExtensionClassifier.Classify(name) == FileCategory.Temporary) return true;
        if (name.StartsWith("~$", StringComparison.Ordinal) || name.EndsWith("~", StringComparison.Ordinal))
            return true;

        return false;
    }

    public static string GetCategory(string path) => FileExtensionClassifier.Classify(path).ToString();

    public static IReadOnlyList<TempLocationDto> GetTempLocations()
    {
        var candidates = new (string Name, string? Path)[]
        {
            ("User Temp", SafePath(Path.GetTempPath())),
            ("Local AppData Temp", SafePath(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Temp"))),
            ("Windows Temp", SafePath(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp")))
        };

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<TempLocationDto>();
        foreach (var (name, path) in candidates)
        {
            if (string.IsNullOrWhiteSpace(path) || !seen.Add(path)) continue;
            result.Add(new TempLocationDto
            {
                Name = name,
                Path = path,
                IsAvailable = Directory.Exists(path)
            });
        }

        return result;
    }

    private static string? SafePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        try
        {
            return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }
        catch
        {
            return null;
        }
    }
}
