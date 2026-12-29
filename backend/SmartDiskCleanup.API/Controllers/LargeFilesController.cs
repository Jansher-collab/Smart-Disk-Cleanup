using Microsoft.AspNetCore.Mvc;
using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Interfaces;

namespace SmartDiskCleanup.API.Controllers;

[ApiController]
[Route("api/large-files")]
public class LargeFilesController : FindingScansControllerBase
{
    private readonly ILargeFileScanService _service;

    public LargeFilesController(ILargeFileScanService service)
    {
        _service = service;
    }

    protected override IFindingScanService ScanService => _service;

    [HttpPost("scans")]
    [ProducesResponseType(typeof(ApiResponse<ScanProgressDto>), StatusCodes.Status202Accepted)]
    public async Task<ActionResult<ApiResponse<ScanProgressDto>>> StartScan(
        [FromBody] LargeFileScanRequest request,
        CancellationToken cancellationToken = default)
    {
        var progress = await _service.StartScanAsync(request, cancellationToken);
        return AcceptedScan(progress);
    }
}

