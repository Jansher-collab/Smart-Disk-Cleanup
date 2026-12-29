using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SmartDiskCleanup.Core.Exceptions;

namespace SmartDiskCleanup.API.Middleware;

public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex) when (context.RequestAborted.IsCancellationRequested)
        {
            _logger.LogInformation(ex, "Request was cancelled.");
            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = 499;
            }
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        var (status, title) = ex switch
        {
            ValidationException => ((int)HttpStatusCode.BadRequest, "Validation failed"),
            NotFoundException => ((int)HttpStatusCode.NotFound, "Resource not found"),
            ConflictException => ((int)HttpStatusCode.Conflict, "Cleanup operation conflict"),
            UnauthorizedAccessException => ((int)HttpStatusCode.Forbidden, "Access denied"),
            FileOperationException => ((int)HttpStatusCode.BadRequest, "File operation failed"),
            ArgumentException => ((int)HttpStatusCode.BadRequest, "Invalid request"),
            _ => ((int)HttpStatusCode.InternalServerError, "An unexpected error occurred")
        };

        if (status >= 500)
            _logger.LogError(ex, "Unhandled exception");
        else
            _logger.LogWarning(ex, "Request failed: {Message}", ex.Message);

        if (context.Response.HasStarted) return;

        // Only validated user-facing messages are returned; avoid leaking absolute paths or internals.
        var detail = status >= 500
            ? "An internal error occurred."
            : ex is ValidationException or FileOperationException
                ? ex.Message
                : title;

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };

        problem.Extensions["traceId"] = context.TraceIdentifier;
        if (ex is ValidationException vex && vex.Errors.Count > 0)
            problem.Extensions["errors"] = vex.Errors;

        context.Response.ContentType = "application/problem+json";
        context.Response.StatusCode = status;
        await context.Response.WriteAsync(JsonSerializer.Serialize(problem));
    }
}
