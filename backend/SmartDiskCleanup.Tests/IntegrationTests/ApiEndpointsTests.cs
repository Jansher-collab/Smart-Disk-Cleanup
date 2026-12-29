using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Infrastructure.Data;

namespace SmartDiskCleanup.Tests.IntegrationTests;

public class ApiEndpointsTests : WebApplicationFactory<Program>
{
    [Fact]
    public async Task Health_ReturnsOk()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task SystemInfo_ReturnsSuccessPayload()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/api/system/info");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<SystemInfoDto>>();
        Assert.NotNull(payload);
        Assert.True(payload.Success);
        Assert.NotNull(payload.Data);
        Assert.Equal("Smart Disk Cleanup & Storage Analyzer", payload.Data.Name);
    }

    [Fact]
    public void MongoDbContext_IsRegisteredWithConfiguredDatabaseName()
    {
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<MongoDbContext>();

        Assert.Equal("SmartDiskCleanupDB", context.Database.DatabaseNamespace.DatabaseName);
    }

    private sealed class SystemInfoDto
    {
        public string Name { get; set; } = string.Empty;
    }
}
