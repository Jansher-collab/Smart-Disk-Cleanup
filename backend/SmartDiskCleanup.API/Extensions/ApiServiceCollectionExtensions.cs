using Microsoft.AspNetCore.Cors.Infrastructure;
using SmartDiskCleanup.API.Configuration;
using SmartDiskCleanup.API.Health;

namespace SmartDiskCleanup.API.Extensions;

public static class ApiServiceCollectionExtensions
{
    public static IServiceCollection AddApiServices(this IServiceCollection services)
    {
        services.AddControllers();
        services.AddProblemDetails();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen();
        services.AddHealthChecks()
            .AddCheck<LocalMongoHealthCheck>("local-mongodb");

        services.AddCors(options =>
        {
            options.AddPolicy(ApiConfiguration.LocalFrontendCorsPolicy, ConfigureLocalCors);
        });

        return services;
    }

    private static void ConfigureLocalCors(CorsPolicyBuilder policy)
    {
        policy
            .SetIsOriginAllowed(ApiConfiguration.IsAllowedOrigin)
            .AllowAnyHeader()
            .AllowAnyMethod();
    }
}
