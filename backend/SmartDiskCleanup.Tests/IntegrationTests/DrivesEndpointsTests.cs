using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using SmartDiskCleanup.Core.DTOs;

namespace SmartDiskCleanup.Tests.IntegrationTests;

public class DrivesEndpointsTests : WebApplicationFactory<Program>
{
    [Fact]
    public async Task GetDrives_ReturnsRealDriveList()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/api/drives");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<DriveInfoDto>>>();
        Assert.NotNull(payload);
        Assert.True(payload.Success);
        Assert.NotNull(payload.Data);
        Assert.NotEmpty(payload.Data);
        Assert.Contains(payload.Data, d => d.IsSystemDrive);
    }

    [Fact]
    public async Task GetSummary_AggregatesReadyDrives()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/api/drives/summary");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<StorageSummaryDto>>();
        Assert.NotNull(payload?.Data);
        Assert.Equal(payload.Data.Drives.Count, payload.Data.DriveCount);
        Assert.True(payload.Data.TotalBytes > 0);
        Assert.Equal(payload.Data.TotalBytes - payload.Data.FreeBytes, payload.Data.UsedBytes);
    }

    [Fact]
    public async Task GetDrive_RejectsInvalidDriveName()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/api/drives/not-a-drive");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
