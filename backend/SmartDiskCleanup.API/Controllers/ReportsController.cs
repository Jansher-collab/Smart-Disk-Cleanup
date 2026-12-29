using Microsoft.AspNetCore.Mvc;
using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Interfaces;

namespace SmartDiskCleanup.API.Controllers;

/// <summary>
/// Real-data storage reports, analytics and CSV/PDF exports.
/// Export uses the same report DTO as the UI so displayed and exported values match.
/// </summary>
[ApiController]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reports;

    public ReportsController(IReportService reports)
    {
        _reports = reports;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<StorageReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<StorageReportDto>>> GetReport(
        CancellationToken cancellationToken = default)
    {
        var report = await _reports.BuildStorageReportAsync(cancellationToken);
        return Ok(ApiResponse<StorageReportDto>.Ok(report));
    }

    [HttpGet("analytics")]
    [ProducesResponseType(typeof(ApiResponse<AnalyticsDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AnalyticsDto>>> GetAnalytics(
        CancellationToken cancellationToken = default)
    {
        var analytics = await _reports.BuildAnalyticsAsync(cancellationToken);
        return Ok(ApiResponse<AnalyticsDto>.Ok(analytics));
    }

    [HttpGet("export")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Export(
        [FromQuery] string format = "csv",
        CancellationToken cancellationToken = default)
    {
        try
        {
            var file = await _reports.ExportReportAsync(format, cancellationToken);
            return File(file.Content, file.ContentType, file.FileName);
        }
        catch (Exception ex) when (ex is ArgumentException or SmartDiskCleanup.Core.Exceptions.ValidationException)
        {
            return Problem(
                title: "Report export failed",
                detail: ex.Message,
                statusCode: StatusCodes.Status400BadRequest);
        }
    }
}
