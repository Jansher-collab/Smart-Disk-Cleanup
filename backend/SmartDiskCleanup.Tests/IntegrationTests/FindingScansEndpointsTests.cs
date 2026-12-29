using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using SmartDiskCleanup.Core.DTOs;

namespace SmartDiskCleanup.Tests.IntegrationTests;

public class FindingScansEndpointsTests : WebApplicationFactory<Program>
{
    [Fact]
    public async Task GetTempLocations_ReturnsAllowlistedDirectories()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/api/temp-files/locations");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<TempLocationDto>>>();
        Assert.NotNull(payload?.Data);
        Assert.NotEmpty(payload.Data);
    }

    [Fact]
    public async Task StartLargeFileScan_RejectsInvalidDrive()
    {
        using var client = CreateClient();

        var response = await client.PostAsJsonAsync("/api/large-files/scans",
            new LargeFileScanRequest { DriveName = "not-a-drive", MinSizeBytes = 1024 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task StartDuplicateScan_RejectsInvalidDrive()
    {
        using var client = CreateClient();

        var response = await client.PostAsJsonAsync("/api/duplicates/scans",
            new DuplicateScanRequest { DriveName = "Z", MinSizeBytes = 1024 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task StartTempScan_RejectsInvalidScope()
    {
        using var client = CreateClient();

        var response = await client.PostAsJsonAsync("/api/temp-files/scans",
            new TempFileScanRequest { Scope = "ArbitraryPath" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetUnknownScan_ReturnsNotFound()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/api/large-files/scans/000000000000000000000000");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
