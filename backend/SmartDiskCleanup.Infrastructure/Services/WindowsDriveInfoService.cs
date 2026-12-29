using System.Security;
using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Interfaces;

namespace SmartDiskCleanup.Infrastructure.Services;

public class WindowsDriveInfoService : IDriveInfoService
{
    private readonly IFileSystemService _fileSystem;

    public WindowsDriveInfoService(IFileSystemService fileSystem)
    {
        _fileSystem = fileSystem;
    }

    public IReadOnlyList<DriveInfoDto> GetDrives()
    {
        var systemRoot = Path.GetPathRoot(Environment.SystemDirectory);
        var result = new List<DriveInfoDto>();

        foreach (var drive in DriveInfo.GetDrives())
        {
            var dto = new DriveInfoDto
            {
                Name = drive.Name.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                RootPath = drive.Name
            };

            try
            {
                dto.DriveType = drive.DriveType.ToString();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
                dto.DriveType = "Unknown";
            }

            try
            {
                dto.IsSystemDrive = !string.IsNullOrWhiteSpace(systemRoot) &&
                    string.Equals(
                        Path.GetFullPath(drive.Name).TrimEnd('\\'),
                        Path.GetFullPath(systemRoot).TrimEnd('\\'),
                        StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                dto.IsSystemDrive = false;
            }

            try
            {
                dto.IsReady = drive.IsReady;
                if (!drive.IsReady)
                {
                    dto.Label = "Unavailable";
                    dto.DriveFormat = "Unknown";
                    result.Add(dto);
                    continue;
                }

                dto.Label = string.IsNullOrWhiteSpace(drive.VolumeLabel) ? "Local Disk" : drive.VolumeLabel;
                dto.DriveFormat = string.IsNullOrWhiteSpace(drive.DriveFormat) ? "Unknown" : drive.DriveFormat;
                dto.TotalBytes = Math.Max(0, drive.TotalSize);
                dto.FreeBytes = Math.Max(0, Math.Min(dto.TotalBytes, drive.AvailableFreeSpace));
                dto.UsedBytes = Math.Max(0, dto.TotalBytes - dto.FreeBytes);
                dto.UsagePercent = dto.TotalBytes > 0
                    ? Math.Round(dto.UsedBytes * 100d / dto.TotalBytes, 1)
                    : 0;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or DriveNotFoundException)
            {
                dto.IsReady = false;
                dto.Label = "Unavailable";
                dto.DriveFormat = "Unknown";
                dto.TotalBytes = 0;
                dto.UsedBytes = 0;
                dto.FreeBytes = 0;
                dto.UsagePercent = 0;
            }

            result.Add(dto);
        }

        return result;
    }
}
