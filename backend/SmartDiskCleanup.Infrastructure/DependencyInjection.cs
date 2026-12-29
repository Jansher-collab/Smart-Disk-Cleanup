using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SmartDiskCleanup.Core.Interfaces;
using SmartDiskCleanup.Core.Models;
using SmartDiskCleanup.Infrastructure.Data;
using SmartDiskCleanup.Infrastructure.Options;
using SmartDiskCleanup.Infrastructure.Repositories;
using SmartDiskCleanup.Infrastructure.Services;

namespace SmartDiskCleanup.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<MongoDbSettings>()
            .Bind(configuration.GetSection(MongoDbSettings.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<MongoDbSettings>, MongoDbSettingsValidator>();
        services.AddSingleton<MongoDbContext>();
        services.AddSingleton<IHostedService, MongoDbInitializer>();

        services.AddSingleton<IFileSystemService, WindowsFileSystemService>();
        services.AddSingleton<IHashService, Sha256HashService>();
        services.AddSingleton<IDriveInfoService, WindowsDriveInfoService>();
        services.AddSingleton<IScanHistoryRepository, MongoScanHistoryRepository>();
        services.AddSingleton<IScanFindingsRepository, MongoScanFindingsRepository>();
        services.AddSingleton<IRepository<CleanupRecord>>(sp =>
            new MongoRepository<CleanupRecord>(
                sp.GetRequiredService<MongoDbContext>(), MongoCollectionNames.CleanupRecords));
        services.AddSingleton<IRepository<AppSettingsDocument>>(sp =>
            new MongoRepository<AppSettingsDocument>(
                sp.GetRequiredService<MongoDbContext>(), MongoCollectionNames.AppSettings));

        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<IHistoryService, HistoryService>();
        services.AddSingleton<IReportService, ReportService>();

        services.AddSingleton<IDriveAnalysisService, BackgroundDriveAnalysisService>();
        services.AddHostedService(sp => (BackgroundDriveAnalysisService)sp.GetRequiredService<IDriveAnalysisService>());

        services.AddSingleton<ILargeFileScanService, BackgroundLargeFileScanService>();
        services.AddSingleton<ITempFileScanService, BackgroundTempFileScanService>();
        services.AddSingleton<IDuplicateFileScanService, BackgroundDuplicateFileScanService>();
        services.AddHostedService(sp => (BackgroundLargeFileScanService)sp.GetRequiredService<ILargeFileScanService>());
        services.AddHostedService(sp => (BackgroundTempFileScanService)sp.GetRequiredService<ITempFileScanService>());
        services.AddHostedService(sp => (BackgroundDuplicateFileScanService)sp.GetRequiredService<IDuplicateFileScanService>());

        services.AddSingleton<IRecycleBinService, WindowsRecycleBinService>();
        services.AddSingleton<ICleanupService, BackgroundCleanupService>();
        services.AddHostedService(sp => (BackgroundCleanupService)sp.GetRequiredService<ICleanupService>());

        return services;
    }
}
