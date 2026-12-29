using SmartDiskCleanup.Core.Interfaces;

namespace SmartDiskCleanup.Infrastructure.Services;

public class WindowsFileSystemService : IFileSystemService
{
    private static readonly string[] ProtectedRoots =
    [
        Environment.GetFolderPath(Environment.SpecialFolder.Windows),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData)
    ];

    public bool PathExists(string path) => !string.IsNullOrWhiteSpace(path) && (File.Exists(path) || Directory.Exists(path));

    public string NormalizePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Path is required.", nameof(path));
        return Path.GetFullPath(path.Trim());
    }

    public bool IsProtectedPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return true;

        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(path);
        }
        catch
        {
            // If we cannot normalize the path safely, treat it as protected.
            return true;
        }

        foreach (var root in ProtectedRoots)
        {
            if (string.IsNullOrWhiteSpace(root)) continue;
            var normalizedRoot = Path.GetFullPath(root)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var normalizedPath = fullPath
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

            if (normalizedPath.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
