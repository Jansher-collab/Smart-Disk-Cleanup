using Microsoft.AspNetCore.Mvc;
using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Exceptions;
using SmartDiskCleanup.Core.Interfaces;

namespace SmartDiskCleanup.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DrivesController : ControllerBase
{
    private readonly IDriveInfoService _driveInfo;

    public DrivesController(IDriveInfoService driveInfo)
    {
        _driveInfo = driveInfo;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<DriveInfoDto>>), StatusCodes.Status200OK)]
    public ActionResult<ApiResponse<IReadOnlyList<DriveInfoDto>>> GetDrives()
    {
        return Ok(ApiResponse<IReadOnlyList<DriveInfoDto>>.Ok(_driveInfo.GetDrives()));
    }

    [HttpGet("summary")]
    [ProducesResponseType(typeof(ApiResponse<StorageSummaryDto>), StatusCodes.Status200OK)]
    public ActionResult<ApiResponse<StorageSummaryDto>> GetSummary()
    {
        var drives = _driveInfo.GetDrives();
        var ready = drives.Where(d => d.IsReady).ToList();
        var total = ready.Sum(d => d.TotalBytes);
        var used = ready.Sum(d => d.UsedBytes);
        var free = ready.Sum(d => d.FreeBytes);

        var summary = new StorageSummaryDto
        {
            TotalBytes = total,
            UsedBytes = used,
            FreeBytes = free,
            UsagePercent = total > 0 ? Math.Round(used * 100d / total, 1) : 0,
            DriveCount = drives.Count,
            ReadyDriveCount = ready.Count,
            GeneratedAtUtc = DateTime.UtcNow,
            Drives = drives
        };

        return Ok(ApiResponse<StorageSummaryDto>.Ok(summary));
    }

    [HttpGet("{driveName}")]
    [ProducesResponseType(typeof(ApiResponse<DriveInfoDto>), StatusCodes.Status200OK)]
    public ActionResult<ApiResponse<DriveInfoDto>> GetDrive(string driveName)
    {
        var normalized = driveName.Trim().Replace("/", "\\").TrimEnd('\\');
        if (normalized.Length == 1 && char.IsLetter(normalized[0]))
            normalized += ":";

        if (normalized.Length != 2 || !char.IsLetter(normalized[0]) || normalized[1] != ':')
            throw new ValidationException("Invalid drive name. Use a Windows drive letter such as 'C:'.");

        var key = char.ToUpperInvariant(normalized[0]) + ":";
        var drive = _driveInfo.GetDrives()
            .FirstOrDefault(d => string.Equals(d.Name, key, StringComparison.OrdinalIgnoreCase));

        if (drive is null)
            throw new NotFoundException("Drive", key);

        return Ok(ApiResponse<DriveInfoDto>.Ok(drive));
    }
}
