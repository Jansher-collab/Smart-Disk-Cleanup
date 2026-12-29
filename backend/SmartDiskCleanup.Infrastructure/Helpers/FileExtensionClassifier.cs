using SmartDiskCleanup.Core.Enums;

namespace SmartDiskCleanup.Infrastructure.Helpers;

public static class FileExtensionClassifier
{
    public static FileCategory Classify(string extensionOrFileName)
    {
        var ext = Path.GetExtension(extensionOrFileName).ToLowerInvariant();

        return ext switch
        {
            ".tmp" or ".temp" or ".cache" or ".log" or ".etl" or ".chk" or ".dmp" => FileCategory.Temporary,
            ".pdf" or ".doc" or ".docx" or ".xls" or ".xlsx" or ".ppt" or ".pptx" or
            ".txt" or ".csv" or ".md" or ".rtf" or ".odt" or ".ods" => FileCategory.Document,
            ".jpg" or ".jpeg" or ".png" or ".gif" or ".bmp" or ".webp" or ".svg" or
            ".ico" or ".heic" or ".tiff" or ".psd" => FileCategory.Image,
            ".mp4" or ".mkv" or ".avi" or ".mov" or ".wmv" or ".webm" or ".m4v" => FileCategory.Video,
            ".mp3" or ".wav" or ".flac" or ".aac" or ".m4a" or ".ogg" or ".wma" => FileCategory.Audio,
            ".zip" or ".7z" or ".rar" or ".tar" or ".gz" or ".iso" or ".cab" => FileCategory.Archive,
            ".exe" or ".msi" or ".dll" or ".appx" or ".appxbundle" or ".bat" or ".cmd" or ".ps1" => FileCategory.Application,
            "" => FileCategory.Other,
            _ => FileCategory.Other
        };
    }
}
