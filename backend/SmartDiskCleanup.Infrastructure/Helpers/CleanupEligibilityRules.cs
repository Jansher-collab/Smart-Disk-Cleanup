using System.Text.RegularExpressions;
using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Enums;
using SmartDiskCleanup.Core.Interfaces;

namespace SmartDiskCleanup.Infrastructure.Helpers;

/// <summary>
/// Shared revalidation rules for cleanup candidates. A file is eligible only when it is a
/// regular temporary file inside a non-protected allowlisted user temp location.
/// Protected roots, traversal segments, reparse points, directories, and non-temp files are rejected.
/// </summary>
public static class CleanupEligibilityRules
{
    private static readonly Regex LocalDriveRoot = new(@"^[A-Za-z]:\\$", RegexOptions.Compiled);

    public static IReadOnlyList<string> GetCleanupTempRoots(IFileSystemService fileSystem) =>
        TemporaryFileRules.GetTempLocations()
            .Where(l => l.IsAvailable && !fileSystem.IsProtectedPath(l.Path))
            .Select(l => l.Path)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    public static CleanupEligibility Evaluate(
        string? path,
        IFileSystemService fileSystem,
        out string? reason,
        out FileInfo? info)
    {
        reason = null;
        info = null;

        if (string.IsNullOrWhiteSpace(path))
        {
            reason = "Path is missing.";
            return CleanupEligibility.Ineligible;
        }

        if (!IsSafeLocalFilePath(path, out var normalized))
        {
            reason = "Unsafe path, directory traversal, or non-local drive rejected.";
            return CleanupEligibility.Ineligible;
        }

        if (SafeDirectoryTraversal.IsSkippedSystemDirectory(normalized))
        {
            reason = "Protected system directory.";
            return CleanupEligibility.Protected;
        }

        if (fileSystem.IsProtectedPath(normalized))
        {
            reason = "Protected Windows, Program Files, or ProgramData location.";
            return CleanupEligibility.Protected;
        }

        var tempRoot = FindAllowlistedTempRoot(normalized, fileSystem);
        if (tempRoot is null)
        {
            reason = "Outside allowlisted user temporary directories.";
            return CleanupEligibility.Ineligible;
        }

        // Check every parent segment between the allowlisted root and the candidate:
        // a junction/symlink in a parent could redirect the path outside the temp root.
        if (HasReparsePointInPath(normalized, tempRoot))
        {
            reason = "Reparse point or symbolic link in the candidate path.";
            return CleanupEligibility.Ineligible;
        }

        if (Directory.Exists(normalized))
        {
            reason = "Directories are not eligible for Recycle Bin file cleanup.";
            return CleanupEligibility.Ineligible;
        }

        if (!FileMetadataReader.TryRead(normalized, out info, out var error))
        {
            if (error is null)
            {
                reason = "Reparse point or symbolic link.";
                return CleanupEligibility.Ineligible;
            }

            reason = error switch
            {
                UnauthorizedAccessException => "Access denied.",
                FileNotFoundException or DirectoryNotFoundException => "File is missing.",
                IOException => "File is locked or in use.",
                _ => $"Inaccessible ({error.GetType().Name})."
            };
            return CleanupEligibility.Inaccessible;
        }

        if (info is null)
        {
            reason = "File metadata is unavailable.";
            return CleanupEligibility.Inaccessible;
        }

        if (!TemporaryFileRules.IsTemporaryCandidate(info.FullName))
        {
            reason = "Not a temporary file candidate.";
            return CleanupEligibility.Ineligible;
        }

        reason = "Eligible for Recycle Bin.";
        return CleanupEligibility.Eligible;
    }

    public static bool IsSafeLocalFilePath(string path, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(path)) return false;
        if (path.Contains('\0') || path.Contains('*') || path.Contains('?')) return false;
        if (path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .Any(segment => segment == "..")) return false;
        if (Path.GetInvalidPathChars().Any(path.Contains)) return false;
        if (!Path.IsPathFullyQualified(path)) return false;

        var root = Path.GetPathRoot(path);
        if (string.IsNullOrEmpty(root) || !LocalDriveRoot.IsMatch(root)) return false;

        try
        {
            normalized = Path.GetFullPath(path);
        }
        catch (Exception ex) when (SafeDirectoryTraversal.IsRecoverableFileSystemException(ex))
        {
            return false;
        }

        if (!normalized.StartsWith(root, StringComparison.OrdinalIgnoreCase)) return false;
        if (string.Equals(normalized.TrimEnd('\\'), root.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
            return false;

        return true;
    }

    public static string? NormalizeLocalPath(string? path) =>
        !string.IsNullOrWhiteSpace(path) && IsSafeLocalFilePath(path, out var normalized)
            ? normalized
            : null;

    public static bool IsInsideAllowlistedTempRoot(string normalizedPath, IFileSystemService fileSystem) =>
        FindAllowlistedTempRoot(normalizedPath, fileSystem) is not null;

    private static string? FindAllowlistedTempRoot(string normalizedPath, IFileSystemService fileSystem)
    {
        foreach (var root in GetCleanupTempRoots(fileSystem))
        {
            var prefix = root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (normalizedPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return root;
        }
        return null;
    }

    public static bool HasReparsePointInPath(string normalizedPath, string tempRoot)
    {
        var root = tempRoot.TrimEnd(Path.DirectorySeparatorChar);
        if (!normalizedPath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            return true;

        var remainder = normalizedPath.Substring(root.Length);
        var current = root;
        foreach (var segment in remainder.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            if (SafeDirectoryTraversal.IsReparsePoint(current))
                return true;
        }
        return false;
    }

    public static bool MatchesScannedMetadata(FileInfo current, CleanupItemRequest expected)
    {
        if (current.Length != expected.ExpectedSizeBytes) return false;
        if (expected.ExpectedModifiedAtUtc == default) return false;

        // JS Date values and JSON round-trips preserve millisecond precision; truncate both sides.
        return TruncateToMilliseconds(current.LastWriteTimeUtc) ==
               TruncateToMilliseconds(expected.ExpectedModifiedAtUtc);
    }

    private static DateTime TruncateToMilliseconds(DateTime value) =>
        new(value.Ticks - value.Ticks % TimeSpan.TicksPerMillisecond, DateTimeKind.Utc);
}
