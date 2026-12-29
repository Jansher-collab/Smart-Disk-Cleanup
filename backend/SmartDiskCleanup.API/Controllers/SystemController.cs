using Microsoft.AspNetCore.Mvc;
using SmartDiskCleanup.Core.DTOs;

namespace SmartDiskCleanup.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SystemController : ControllerBase
{
    [HttpGet("info")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public ActionResult<ApiResponse<object>> GetInfo()
    {
        var data = new
        {
            name = "Smart Disk Cleanup & Storage Analyzer",
            version = typeof(SystemController).Assembly.GetName().Version?.ToString() ?? "1.0.0",
            machineName = Environment.MachineName,
            os = Environment.OSVersion.ToString(),
            framework = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription
        };

        return Ok(ApiResponse<object>.Ok(data));
    }
}
