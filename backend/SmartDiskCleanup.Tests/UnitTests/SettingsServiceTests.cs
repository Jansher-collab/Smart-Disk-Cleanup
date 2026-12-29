using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Exceptions;
using SmartDiskCleanup.Core.Interfaces;
using SmartDiskCleanup.Core.Models;
using SmartDiskCleanup.Infrastructure.Services;

namespace SmartDiskCleanup.Tests.UnitTests;

public class SettingsServiceTests
{
    [Fact]
    public async Task GetAsync_ReturnsDefaultsWhenMissing()
    {
        var repo = new Mock<IRepository<AppSettingsDocument>>();
        repo.Setup(r => r.GetByIdAsync("default", It.IsAny<CancellationToken>()))
            .ReturnsAsync((AppSettingsDocument?)null);
        var svc = new SettingsService(repo.Object, NullLogger<SettingsService>.Instance);

        var result = await svc.GetAsync();

        Assert.True(result.ConfirmBeforeCleanup);
        Assert.True(result.SendToRecycleBin);
        Assert.True(result.ProtectSystemFiles);
        Assert.Equal(100L * 1024 * 1024, result.LargeFileThresholdBytes);
        Assert.Equal("csv", result.DefaultReportFormat);
    }

    [Fact]
    public async Task UpdateAsync_RejectsDisablingSafetyGuarantees()
    {
        var repo = new Mock<IRepository<AppSettingsDocument>>();
        var svc = new SettingsService(repo.Object, NullLogger<SettingsService>.Instance);

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            svc.UpdateAsync(new AppSettingsDto { ConfirmBeforeCleanup = false }));

        Assert.Contains("safety guarantees", ex.Message, StringComparison.OrdinalIgnoreCase);
        repo.Verify(r => r.InsertAsync(It.IsAny<AppSettingsDocument>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_RejectsInvalidScope()
    {
        var repo = new Mock<IRepository<AppSettingsDocument>>();
        var svc = new SettingsService(repo.Object, NullLogger<SettingsService>.Instance);

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            svc.UpdateAsync(new AppSettingsDto { DefaultTempScanScope = "C:\\" }));

        Assert.Contains("scope", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task UpdateAsync_PersistsValidatedSettings()
    {
        var repo = new Mock<IRepository<AppSettingsDocument>>();
        repo.Setup(r => r.GetByIdAsync("default", It.IsAny<CancellationToken>()))
            .ReturnsAsync((AppSettingsDocument?)null);
        repo.Setup(r => r.InsertAsync(It.IsAny<AppSettingsDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AppSettingsDocument doc, CancellationToken _) => doc);

        var svc = new SettingsService(repo.Object, NullLogger<SettingsService>.Instance);

        var result = await svc.UpdateAsync(new AppSettingsDto
        {
            LargeFileThresholdBytes = 200L * 1024 * 1024,
            DuplicateMinSizeBytes = 2L * 1024 * 1024,
            DefaultTempScanScope = "UserTemp",
            DefaultDriveName = "c",
            DashboardRefreshSeconds = 30,
            DefaultHistoryPageSize = 10,
            DefaultReportFormat = "PDF",
            ShowCategoryChart = false,
            ShowRecentScans = true,
            EnableAnimations = false,
            ReducedMotion = true,
            IncludeErrorSamplesInReports = true,
            RequireExplicitAcknowledgement = true,
            ShowCleanupWarnings = true,
            ConfirmBeforeCleanup = true,
            SendToRecycleBin = true,
            ProtectSystemFiles = true,
        });

        Assert.Equal("C:", result.DefaultDriveName);
        Assert.Equal("pdf", result.DefaultReportFormat);
        Assert.Equal(200L * 1024 * 1024, result.LargeFileThresholdBytes);
        Assert.Equal("UserTemp", result.DefaultTempScanScope);
        repo.Verify(r => r.InsertAsync(It.Is<AppSettingsDocument>(d =>
            d.Key == "default" && d.DefaultDriveName == "C:" && d.DefaultReportFormat == "pdf"),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
