using Serilog;
using SmartDiskCleanup.API.Configuration;
using SmartDiskCleanup.API.Extensions;
using SmartDiskCleanup.API.Middleware;
using SmartDiskCleanup.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Local-only security boundary: never allow non-loopback binding (CORS does not protect non-browser callers).
var configuredUrls = builder.Configuration["urls"] ?? builder.Configuration["ASPNETCORE_URLS"];
if (!string.IsNullOrWhiteSpace(configuredUrls))
{
    foreach (var raw in configuredUrls.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    {
        if (!Uri.TryCreate(raw, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
            !IsLoopback(uri.Host))
        {
            throw new InvalidOperationException(
                "Smart Disk Cleanup binds to loopback only for security. Use http://localhost:<port> or http://127.0.0.1:<port>.");
        }
    }
}
else if (builder.Environment.IsProduction())
{
    builder.WebHost.UseUrls("http://127.0.0.1:5295");
}

static bool IsLoopback(string host) =>
    string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) ||
    string.Equals(host, "127.0.0.1", StringComparison.Ordinal) ||
    string.Equals(host, "[::1]", StringComparison.Ordinal) ||
    string.Equals(host, "::1", StringComparison.Ordinal);

builder.Host.UseSerilog((context, services, loggerConfiguration) =>
{
    loggerConfiguration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .WriteTo.Console();
});

builder.Services.AddApiServices();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// The desktop app hosts the backend locally. HTTPS redirection is intentionally not forced
// to keep local development/packaging simple and avoid certificate issues.
app.UseCors(ApiConfiguration.LocalFrontendCorsPolicy);

app.MapHealthChecks("/health");
app.MapControllers();

app.Run();

public partial class Program { }
