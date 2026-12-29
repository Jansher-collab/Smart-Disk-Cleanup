using Microsoft.AspNetCore.Mvc;
using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Interfaces;

namespace SmartDiskCleanup.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SettingsController : ControllerBase
{
    private readonly ISettingsService _settings;

    public SettingsController(ISettingsService settings)
    {
        _settings = settings;
    }

    /// <summary>Returns persisted application settings, or safe defaults for first-time users.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<AppSettingsDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AppSettingsDto>>> GetAsync(
        CancellationToken cancellationToken = default)
    {
        var current = await _settings.GetAsync(cancellationToken);
        return Ok(ApiResponse<AppSettingsDto>.Ok(current));
    }

    /// <summary>Validates and persists application settings in MongoDB.</summary>
    [HttpPut]
    [ProducesResponseType(typeof(ApiResponse<AppSettingsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApiResponse<AppSettingsDto>>> UpdateAsync(
        [FromBody] AppSettingsDto request,
        CancellationToken cancellationToken = default)
    {
        var updated = await _settings.UpdateAsync(request, cancellationToken);
        return Ok(ApiResponse<AppSettingsDto>.Ok(updated, "Settings saved."));
    }
}
