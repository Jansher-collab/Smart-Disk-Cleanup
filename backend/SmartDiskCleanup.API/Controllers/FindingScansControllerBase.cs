using Microsoft.AspNetCore.Mvc;
using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Interfaces;

namespace SmartDiskCleanup.API.Controllers;

/// <summary>
/// Shared progress, cancellation, and results endpoints for Phase 3 finding scans.
/// </summary>
[ApiController]
public abstract class FindingScansControllerBase : ControllerBase
{
    protected abstract IFindingScanService ScanService { get; }

    [HttpGet("scans/{scanId}")]
    [ProducesResponseType(typeof(ApiResponse<ScanProgressDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ScanProgressDto>>> GetScanProgress(
        string scanId,
        CancellationToken cancellationToken = default)
    {
        var progress = await ScanService.GetProgressAsync(scanId, cancellationToken);
        if (progress is null)
            return NotFound(ApiResponse<ScanProgressDto>.Fail($"Scan '{scanId}' was not found."));

        return Ok(ApiResponse<ScanProgressDto>.Ok(progress));
    }

    [HttpPost("scans/{scanId}/cancel")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public ActionResult<ApiResponse<bool>> CancelScan(string scanId)
    {
        if (!ScanService.TryCancel(scanId))
            return Conflict(ApiResponse<bool>.Fail("Scan is not active or was not found."));

        return Ok(ApiResponse<bool>.Ok(true, "Cancellation requested."));
    }

    [HttpGet("scans/{scanId}/results")]
    [ProducesResponseType(typeof(ApiResponse<FindingsResultDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<FindingsResultDto>>> GetScanResults(
        string scanId,
        CancellationToken cancellationToken = default)
    {
        var results = await ScanService.GetResultsAsync(scanId, cancellationToken);
        if (results is null)
            return NotFound(ApiResponse<FindingsResultDto>.Fail($"Results for scan '{scanId}' were not found."));

        return Ok(ApiResponse<FindingsResultDto>.Ok(results));
    }

    protected ActionResult<ApiResponse<ScanProgressDto>> AcceptedScan(ScanProgressDto progress)
    {
        return AcceptedAtAction(nameof(GetScanProgress), new { scanId = progress.ScanId },
            ApiResponse<ScanProgressDto>.Ok(progress, "Scan started."));
    }
}
