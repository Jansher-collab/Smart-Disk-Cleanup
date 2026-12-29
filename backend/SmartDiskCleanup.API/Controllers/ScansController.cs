using Microsoft.AspNetCore.Mvc;
using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Interfaces;

namespace SmartDiskCleanup.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ScansController : ControllerBase
{
    private readonly IDriveAnalysisService _analysis;
    private readonly IScanHistoryRepository _history;

    public ScansController(IDriveAnalysisService analysis, IScanHistoryRepository history)
    {
        _analysis = analysis;
        _history = history;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ScanProgressDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ScanProgressDto>>>> GetScans(
        [FromQuery] int limit = 20,
        CancellationToken cancellationToken = default)
    {
        var clamped = Math.Clamp(limit, 1, 100);
        var records = await _history.GetRecentAsync(clamped, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<ScanProgressDto>>.Ok(
            records.Select(ScanProgressDto.FromRecord).ToList()));
    }

    [HttpGet("{scanId}")]
    [ProducesResponseType(typeof(ApiResponse<ScanProgressDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ScanProgressDto>>> GetScan(
        string scanId,
        CancellationToken cancellationToken = default)
    {
        var progress = await _analysis.GetProgressAsync(scanId, cancellationToken);
        if (progress is null)
            return NotFound(ApiResponse<ScanProgressDto>.Fail($"Scan '{scanId}' was not found."));

        return Ok(ApiResponse<ScanProgressDto>.Ok(progress));
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<ScanProgressDto>), StatusCodes.Status202Accepted)]
    public async Task<ActionResult<ApiResponse<ScanProgressDto>>> StartScan(
        [FromBody] StartScanRequest request,
        CancellationToken cancellationToken = default)
    {
        var progress = await _analysis.StartScanAsync(request.DriveName, cancellationToken);
        return AcceptedAtAction(nameof(GetScan), new { scanId = progress.ScanId },
            ApiResponse<ScanProgressDto>.Ok(progress, "Scan started."));
    }

    [HttpPost("{scanId}/cancel")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public ActionResult<ApiResponse<bool>> CancelScan(string scanId)
    {
        var cancelled = _analysis.TryCancel(scanId);
        if (!cancelled)
            return Conflict(ApiResponse<bool>.Fail("Scan is not active or was not found."));

        return Ok(ApiResponse<bool>.Ok(true, "Cancellation requested."));
    }
}
