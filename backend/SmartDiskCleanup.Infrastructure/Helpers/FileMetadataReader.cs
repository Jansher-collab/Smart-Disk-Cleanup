namespace SmartDiskCleanup.Infrastructure.Helpers;

public static class FileMetadataReader
{
    public static bool TryRead(string path, out FileInfo? info, out Exception? error)
    {
        info = null;
        error = null;
        try
        {
            var fileInfo = new FileInfo(path);
            // FileInfo.Attributes returns -1 (all bits set) for a missing path on Windows,
            // which would otherwise be misreported as a reparse point.
            if (!fileInfo.Exists)
            {
                error = new FileNotFoundException("File does not exist.", path);
                return false;
            }

            if ((fileInfo.Attributes & FileAttributes.ReparsePoint) != 0)
                return false;

            // Touch Length/LastWriteTimeUtc here so failures are handled at the call site.
            _ = fileInfo.Length;
            _ = fileInfo.LastWriteTimeUtc;
            info = fileInfo;
            return true;
        }
        catch (Exception ex) when (SafeDirectoryTraversal.IsRecoverableFileSystemException(ex))
        {
            error = ex;
            return false;
        }
    }
}
