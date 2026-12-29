namespace SmartDiskCleanup.Core.Exceptions;

public class FileOperationException : Exception
{
    public string? FilePath { get; }

    public FileOperationException(string message, string? filePath = null, Exception? inner = null)
        : base(message, inner)
    {
        FilePath = filePath;
    }
}
