namespace SmartDiskCleanup.Core.Interfaces;

public interface IFileSystemService
{
    bool PathExists(string path);
    bool IsProtectedPath(string path);
    string NormalizePath(string path);
}
