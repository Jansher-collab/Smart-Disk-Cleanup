namespace SmartDiskCleanup.API.Configuration;

public static class ApiConfiguration
{
    public const string LocalFrontendCorsPolicy = "LocalFrontend";

    public static readonly string[] LocalFrontendOrigins =
    [
        "http://localhost:5173",
        "http://127.0.0.1:5173"
    ];

    public static bool IsAllowedOrigin(string? origin)
    {
        if (string.IsNullOrWhiteSpace(origin))
            return false;

        // Packaged Electron loads the frontend from file:// which uses the literal "null" origin.
        if (string.Equals(origin, "null", StringComparison.OrdinalIgnoreCase))
            return true;

        return LocalFrontendOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase);
    }
}
