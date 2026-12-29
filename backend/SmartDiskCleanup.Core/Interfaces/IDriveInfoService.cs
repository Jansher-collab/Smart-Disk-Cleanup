using SmartDiskCleanup.Core.DTOs;

namespace SmartDiskCleanup.Core.Interfaces;

public interface IDriveInfoService
{
    IReadOnlyList<DriveInfoDto> GetDrives();
}
