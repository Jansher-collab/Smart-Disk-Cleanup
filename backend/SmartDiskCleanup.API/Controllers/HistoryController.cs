using Microsoft.AspNetCore.Mvc;
using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Interfaces;

namespace SmartDiskCleanup.API.Controllers;

/// <summary>
/// Searchable, filterable and paginated scan and cleanup history over persisted metadata.
/// </summary>
[ApiController]
[Route("api/history")]
public class HistoryController : ControllerBase
{
    private readonly IHistoryService _history;

    public HistoryController(IHistoryService history)
    {
        _history = history;
    }

    [HttpGet("scans")]
    [ProducesResponseType(typeof(ApiResponse<PagedResultDto<ScanHistoryItemDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResultDto<ScanHistoryItemDto>>>> GetScans(
        [FromQuery] string? search = null,
        [FromQuery] string? scanType = null,
        [FromQuery] string? status = null,
        [FromQuery] string sortBy = "date",
        [FromQuery] string sortDirection = "desc",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _history.GetScanHistoryAsync(
            search, scanType, status, sortBy, sortDirection, page, pageSize, cancellationToken);
        return Ok(ApiResponse<PagedResultDto<ScanHistoryItemDto>>.Ok(result));
    }

    [HttpGet("scans/{scanId}")]
    [ProducesResponseType(typeof(ApiResponse<ScanHistoryDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ScanHistoryDetailDto>>> GetScanDetail(
        string scanId,
        CancellationToken cancellationToken = default)
    {
        var detail = await _history.GetScanDetailAsync(scanId, cancellationToken);
        if (detail is null)
            return NotFound(ApiResponse<ScanHistoryDetailDto>.Fail($"Scan '{scanId}' was not found."));

        return Ok(ApiResponse<ScanHistoryDetailDto>.Ok(detail));
    }

    [HttpGet("cleanups")]
    [ProducesResponseType(typeof(ApiResponse<PagedResultDto<CleanupHistoryItemDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResultDto<CleanupHistoryItemDto>>>> GetCleanups(
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        [FromQuery] string sortBy = "date",
        [FromQuery] string sortDirection = "desc",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _history.GetCleanupHistoryAsync(
            search, status, sortBy, sortDirection, page, pageSize, cancellationToken);
        return Ok(ApiResponse<PagedResultDto<CleanupHistoryItemDto>>.Ok(result));
    }

    [HttpGet("cleanups/{cleanupId}")]
    [ProducesResponseType(typeof(ApiResponse<CleanupHistoryDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<CleanupHistoryDetailDto>>> GetCleanupDetail(
        string cleanupId,
        CancellationToken cancellationToken = default)
    {
        var detail = await _history.GetCleanupDetailAsync(cleanupId, cancellationToken);
        if (detail is null)
            return NotFound(ApiResponse<CleanupHistoryDetailDto>.Fail($"Cleanup '{cleanupId}' was not found."));

        return Ok(ApiResponse<CleanupHistoryDetailDto>.Ok(detail));
    }
}
