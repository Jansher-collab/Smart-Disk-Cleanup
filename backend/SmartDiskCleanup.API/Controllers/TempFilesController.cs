using Microsoft.AspNetCore.Mvc;
using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Interfaces;

namespace SmartDiskCleanup.API.Controllers;

[ApiController]
[Route("api/temp-files")]
public class TempFilesController : FindingScansControllerBase
{
    private readonly ITempFileScanService _service;

    public TempFilesController(ITempFileScanService service)
    {
        _service = service;
    }

    protected override IFindingScanService ScanService => _service;

    [HttpGet("locations")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<TempLocationDto>>), StatusCodes.Status200OK)]
    public ActionResult<ApiResponse<IReadOnlyList<TempLocationDto>>> GetLocations()
    {
        return Ok(ApiResponse<IReadOnlyList<TempLocationDto>>.Ok(_service.GetLocations()));
    }

    [HttpPost("scans")]
    [ProducesResponseType(typeof(ApiResponse<ScanProgressDto>), StatusCodes.Status202Accepted)]
    public async Task<ActionResult<ApiResponse<ScanProgressDto>>> StartScan(
        [FromBody] TempFileScanRequest? request,
        CancellationToken cancellationToken = default)
    {
        var progress = await _service.StartScanAsync(request ?? new TempFileScanRequest(), cancellationToken);
        return AcceptedScan(progress);
    }
}

