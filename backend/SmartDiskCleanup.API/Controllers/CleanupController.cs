using Microsoft.AspNetCore.Mvc;
using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Interfaces;

namespace SmartDiskCleanup.API.Controllers;

[ApiController]
[Route("api/cleanup")]
public class CleanupController : ControllerBase
{
    private readonly ICleanupService _service;

    public CleanupController(ICleanupService service)
    {
        _service = service;
    }

    [HttpGet("candidates")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<CleanupCandidateDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CleanupCandidateDto>>>> GetCandidates(
        [FromQuery] string? scanId = null,
        CancellationToken cancellationToken = default)
    {
        var candidates = await _service.GetCandidatesAsync(scanId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<CleanupCandidateDto>>.Ok(candidates));
    }

    [HttpPost("validate")]
    [ProducesResponseType(typeof(ApiResponse<CleanupValidationDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<CleanupValidationDto>>> Validate(
        [FromBody] CleanupRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var validation = await _service.ValidateAsync(request, cancellationToken);
        return Ok(ApiResponse<CleanupValidationDto>.Ok(validation));
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<CleanupProgressDto>), StatusCodes.Status202Accepted)]
    public async Task<ActionResult<ApiResponse<CleanupProgressDto>>> StartCleanup(
        [FromBody] CleanupRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var progress = await _service.StartCleanupAsync(request, cancellationToken);
        return AcceptedAtAction(nameof(GetProgress), new { cleanupId = progress.CleanupId },
            ApiResponse<CleanupProgressDto>.Ok(progress, "Cleanup started."));
    }

    [HttpGet("{cleanupId}")]
    [ProducesResponseType(typeof(ApiResponse<CleanupProgressDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<CleanupProgressDto>>> GetProgress(
        string cleanupId,
        CancellationToken cancellationToken = default)
    {
        var progress = await _service.GetProgressAsync(cleanupId, cancellationToken);
        if (progress is null)
            return NotFound(ApiResponse<CleanupProgressDto>.Fail($"Cleanup '{cleanupId}' was not found."));

        return Ok(ApiResponse<CleanupProgressDto>.Ok(progress));
    }

    [HttpPost("{cleanupId}/cancel")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public ActionResult<ApiResponse<bool>> CancelCleanup(string cleanupId)
    {
        if (!_service.TryCancel(cleanupId))
            return Conflict(ApiResponse<bool>.Fail("Cleanup is not active or was not found."));

        return Ok(ApiResponse<bool>.Ok(true, "Cancellation requested."));
    }

    [HttpGet("{cleanupId}/result")]
    [ProducesResponseType(typeof(ApiResponse<CleanupResultDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<CleanupResultDto>>> GetResult(
        string cleanupId,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.GetResultAsync(cleanupId, cancellationToken);
        if (result is null)
            return NotFound(ApiResponse<CleanupResultDto>.Fail($"Cleanup result '{cleanupId}' was not found."));

        return Ok(ApiResponse<CleanupResultDto>.Ok(result));
    }

    [HttpGet("history")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<CleanupProgressDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CleanupProgressDto>>>> GetHistory(
        [FromQuery] int limit = 20,
        CancellationToken cancellationToken = default)
    {
        var history = await _service.GetHistoryAsync(limit, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<CleanupProgressDto>>.Ok(history));
    }
}
