using Microsoft.AspNetCore.Mvc;
using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Interfaces;

namespace SmartDiskCleanup.API.Controllers;

[ApiController]
[Route("api/duplicates")]
public class DuplicatesController : FindingScansControllerBase
{
    private readonly IDuplicateFileScanService _service;

    public DuplicatesController(IDuplicateFileScanService service)
    {
        _service = service;
    }

    protected override IFindingScanService ScanService => _service;

    [HttpPost("scans")]
    [ProducesResponseType(typeof(ApiResponse<ScanProgressDto>), StatusCodes.Status202Accepted)]
    public async Task<ActionResult<ApiResponse<ScanProgressDto>>> StartScan(
        [FromBody] DuplicateScanRequest request,
        CancellationToken cancellationToken = default)
    {
        var progress = await _service.StartScanAsync(request, cancellationToken);
        return AcceptedScan(progress);
    }
}

