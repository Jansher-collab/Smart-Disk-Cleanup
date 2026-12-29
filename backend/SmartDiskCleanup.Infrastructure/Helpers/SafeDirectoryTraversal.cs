using System.Security;
using SmartDiskCleanup.Core.Interfaces;

namespace SmartDiskCleanup.Infrastructure.Helpers;

/// <summary>
/// Iterative, reparse-point-safe directory traversal shared by all scanning services.
/// Never follows symbolic links, junctions, protected roots, or sensitive system directories.
/// </summary>
public static class SafeDirectoryTraversal
{
    private static readonly HashSet<string> SkippedSystemDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        "$Recycle.Bin", "System Volume Information", "Recovery", "$WinREAgent", "Config.Msi"
    };

    public static bool ShouldSkipDirectory(string path, IFileSystemService fileSystem, bool allowProtectedRoot = false)
    {
        if (string.IsNullOrWhiteSpace(path)) return true;
        if (!allowProtectedRoot && fileSystem.IsProtectedPath(path)) return true;
        if (IsSkippedSystemDirectory(path)) return true;
        return IsReparsePoint(path);
    }

    public static bool IsReparsePoint(string path)
    {
        try
        {
            return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
        }
        catch (Exception ex) when (IsRecoverableFileSystemException(ex))
        {
            return false;
        }
    }

    public static bool IsSkippedSystemDirectory(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return true;
        foreach (var segment in path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
        {
            if (SkippedSystemDirectories.Contains(segment.Trim()))
                return true;
        }
        return false;
    }

    public static bool IsRecoverableFileSystemException(Exception ex) =>
        ex is UnauthorizedAccessException or IOException or DirectoryNotFoundException
            or FileNotFoundException or PathTooLongException or SecurityException;

    /// <summary>
    /// Enumerates file paths beneath <paramref name="root"/> without following reparse points.
    /// <paramref name="allowProtectedRoot"/> is only for explicitly validated allowlisted roots (e.g. Windows Temp).
    /// </summary>
    public static IEnumerable<string> EnumerateFiles(
        string root,
        IFileSystemService fileSystem,
        CancellationToken cancellationToken,
        Action<string, Exception>? onError = null,
        Action? onDirectoryVisited = null,
        bool allowProtectedRoot = false)
    {
        var stack = new Stack<string>();
        stack.Push(root);

        while (stack.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var currentDir = stack.Pop();

            if (ShouldSkipDirectory(currentDir, fileSystem, allowProtectedRoot))
                continue;

            List<string> subdirs;
            List<string> files;
            try
            {
                var dirInfo = new DirectoryInfo(currentDir);
                subdirs = dirInfo.EnumerateDirectories().Select(d => d.FullName).ToList();
                files = dirInfo.EnumerateFiles().Select(f => f.FullName).ToList();
            }
            catch (Exception ex) when (IsRecoverableFileSystemException(ex))
            {
                onError?.Invoke(currentDir, ex);
                continue;
            }

            foreach (var subdir in subdirs)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!ShouldSkipDirectory(subdir, fileSystem, allowProtectedRoot))
                    stack.Push(subdir);
            }

            onDirectoryVisited?.Invoke();

            foreach (var filePath in files)
            {
                cancellationToken.ThrowIfCancellationRequested();
                // Callers revalidate each file with FileMetadataReader (or FileInfo.Attributes)
                // before reading data, so avoid a redundant File.GetAttributes syscall per file.
                yield return filePath;
            }
        }
    }
}
