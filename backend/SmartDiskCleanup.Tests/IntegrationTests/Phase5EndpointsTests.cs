using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using SmartDiskCleanup.Core.DTOs;

namespace SmartDiskCleanup.Tests.IntegrationTests;

public class Phase5EndpointsTests : WebApplicationFactory<Program>
{
    [Fact]
    public async Task GetSettings_ReturnsPersistedDefaults()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/api/settings");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<AppSettingsDto>>();
        Assert.NotNull(payload?.Data);
        Assert.True(payload.Data.ConfirmBeforeCleanup);
        Assert.True(payload.Data.SendToRecycleBin);
        Assert.True(payload.Data.ProtectSystemFiles);
        Assert.True(payload.Data.LargeFileThresholdBytes >= 1024);
    }

    [Fact]
    public async Task PutSettings_RejectsUnsafeValues()
    {
        using var client = CreateClient();

        var response = await client.PutAsJsonAsync("/api/settings", new AppSettingsDto
        {
            ConfirmBeforeCleanup = false,
            SendToRecycleBin = true,
            ProtectSystemFiles = true
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PutSettings_PersistsAndRestoresDefaults()
    {
        using var client = CreateClient();
        var original = await client.GetFromJsonAsync<ApiResponse<AppSettingsDto>>("/api/settings");
        Assert.NotNull(original?.Data);

        try
        {
            var updated = new AppSettingsDto
            {
                ConfirmBeforeCleanup = true,
                SendToRecycleBin = true,
                ProtectSystemFiles = true,
                RequireExplicitAcknowledgement = true,
                ShowCleanupWarnings = true,
                LargeFileThresholdBytes = 200L * 1024 * 1024,
                DuplicateMinSizeBytes = 2L * 1024 * 1024,
                DefaultTempScanScope = "UserTemp",
                DefaultDriveName = null,
                DashboardRefreshSeconds = 30,
                ShowCategoryChart = true,
                ShowRecentScans = true,
                DefaultReportFormat = "pdf",
                DefaultHistoryPageSize = 10,
                IncludeErrorSamplesInReports = true,
                EnableAnimations = false,
                ReducedMotion = true
            };

            var put = await client.PutAsJsonAsync("/api/settings", updated);
            Assert.Equal(HttpStatusCode.OK, put.StatusCode);
            var putPayload = await put.Content.ReadFromJsonAsync<ApiResponse<AppSettingsDto>>();
            Assert.NotNull(putPayload?.Data);
            Assert.Equal(200L * 1024 * 1024, putPayload.Data.LargeFileThresholdBytes);
            Assert.Equal("pdf", putPayload.Data.DefaultReportFormat);
            Assert.Equal(30, putPayload.Data.DashboardRefreshSeconds);

            var get = await client.GetFromJsonAsync<ApiResponse<AppSettingsDto>>("/api/settings");
            Assert.NotNull(get?.Data);
            Assert.Equal("UserTemp", get.Data.DefaultTempScanScope);
            Assert.Equal(10, get.Data.DefaultHistoryPageSize);
        }
        finally
        {
            // Restore original/defaults to avoid polluting the shared local settings document.
            var restore = new AppSettingsDto
            {
                ConfirmBeforeCleanup = true,
                SendToRecycleBin = true,
                ProtectSystemFiles = true,
                RequireExplicitAcknowledgement = original!.Data.RequireExplicitAcknowledgement,
                ShowCleanupWarnings = original.Data.ShowCleanupWarnings,
                LargeFileThresholdBytes = original.Data.LargeFileThresholdBytes,
                DuplicateMinSizeBytes = original.Data.DuplicateMinSizeBytes,
                DefaultTempScanScope = original.Data.DefaultTempScanScope,
                DefaultDriveName = original.Data.DefaultDriveName,
                DashboardRefreshSeconds = original.Data.DashboardRefreshSeconds,
                ShowCategoryChart = original.Data.ShowCategoryChart,
                ShowRecentScans = original.Data.ShowRecentScans,
                DefaultReportFormat = original.Data.DefaultReportFormat,
                DefaultHistoryPageSize = original.Data.DefaultHistoryPageSize,
                IncludeErrorSamplesInReports = original.Data.IncludeErrorSamplesInReports,
                EnableAnimations = original.Data.EnableAnimations,
                ReducedMotion = original.Data.ReducedMotion
            };
            var restoreResponse = await client.PutAsJsonAsync("/api/settings", restore);
            Assert.Equal(HttpStatusCode.OK, restoreResponse.StatusCode);
        }
    }

    [Fact]
    public async Task HistoryEndpoints_ReturnPagedResults()
    {
        using var client = CreateClient();

        var scans = await client.GetAsync("/api/history/scans?page=1&pageSize=5");
        Assert.Equal(HttpStatusCode.OK, scans.StatusCode);
        var scansPayload = await scans.Content.ReadFromJsonAsync<ApiResponse<PagedResultDto<ScanHistoryItemDto>>>();
        Assert.NotNull(scansPayload?.Data);
        Assert.Equal(1, scansPayload.Data.Page);
        Assert.Equal(5, scansPayload.Data.PageSize);

        var cleanups = await client.GetAsync("/api/history/cleanups?page=1&pageSize=5");
        Assert.Equal(HttpStatusCode.OK, cleanups.StatusCode);
        var cleanupsPayload = await cleanups.Content.ReadFromJsonAsync<ApiResponse<PagedResultDto<CleanupHistoryItemDto>>>();
        Assert.NotNull(cleanupsPayload?.Data);
    }

    [Fact]
    public async Task HistoryDetail_UnknownId_ReturnsNotFound()
    {
        using var client = CreateClient();

        var scan = await client.GetAsync("/api/history/scans/000000000000000000000000");
        var cleanup = await client.GetAsync("/api/history/cleanups/000000000000000000000000");

        Assert.Equal(HttpStatusCode.NotFound, scan.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, cleanup.StatusCode);
    }

    [Fact]
    public async Task ReportsAndAnalytics_ReturnOk()
    {
        using var client = CreateClient();

        var reportResponse = await client.GetAsync("/api/reports");
        Assert.Equal(HttpStatusCode.OK, reportResponse.StatusCode);
        var report = await reportResponse.Content.ReadFromJsonAsync<ApiResponse<StorageReportDto>>();
        Assert.NotNull(report?.Data);
        Assert.NotNull(report.Data.CleanupSummary);
        Assert.NotEmpty(report.Data.Notes);

        var analyticsResponse = await client.GetAsync("/api/reports/analytics");
        Assert.Equal(HttpStatusCode.OK, analyticsResponse.StatusCode);
        var analytics = await analyticsResponse.Content.ReadFromJsonAsync<ApiResponse<AnalyticsDto>>();
        Assert.NotNull(analytics?.Data);
        Assert.NotNull(analytics.Data.HistoricalSummary);
    }

    [Fact]
    public async Task ReportExport_ReturnsFile()
    {
        using var client = CreateClient();

        var csv = await client.GetAsync("/api/reports/export?format=csv");
        Assert.Equal(HttpStatusCode.OK, csv.StatusCode);
        Assert.Equal("text/csv", csv.Content.Headers.ContentType?.MediaType);
        var csvBytes = await csv.Content.ReadAsByteArrayAsync();
        Assert.NotEmpty(csvBytes);
        Assert.Contains("attachment", csv.Content.Headers.ContentDisposition?.DispositionType ?? string.Empty);

        var pdf = await client.GetAsync("/api/reports/export?format=pdf");
        Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);
        var pdfBytes = await pdf.Content.ReadAsByteArrayAsync();
        Assert.True(pdfBytes.Length > 100);
        Assert.Equal((byte)'%', pdfBytes[0]);
    }

    [Fact]
    public async Task ReportExport_RejectsInvalidFormat()
    {
        using var client = CreateClient();
        var response = await client.GetAsync("/api/reports/export?format=txt");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
