using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using SmartDiskCleanup.Core.DTOs;
using SmartDiskCleanup.Core.Enums;

namespace SmartDiskCleanup.Tests.IntegrationTests;

public class CleanupEndpointsTests : WebApplicationFactory<Program>
{
    [Fact]
    public async Task GetCandidates_UnknownScan_ReturnsNotFound()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/api/cleanup/candidates?scanId=000000000000000000000000");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task StartCleanup_WithoutConfirmation_ReturnsBadRequest()
    {
        using var client = CreateClient();

        var response = await client.PostAsJsonAsync("/api/cleanup", new CleanupRequestDto
        {
            Confirm = false,
            UseRecycleBin = true,
            Items = [new CleanupItemRequest { Path = @"C:\Temp\example.tmp", ExpectedSizeBytes = 10 }]
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task StartCleanup_WithPermanentDeleteRequested_ReturnsBadRequest()
    {
        using var client = CreateClient();

        var response = await client.PostAsJsonAsync("/api/cleanup", new CleanupRequestDto
        {
            Confirm = true,
            UseRecycleBin = false,
            Items = [new CleanupItemRequest { Path = @"C:\Temp\example.tmp", ExpectedSizeBytes = 10 }]
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task StartCleanup_WithProtectedPath_ReturnsBadRequest()
    {
        using var client = CreateClient();
        var windowsRoot = Environment.GetFolderPath(Environment.SpecialFolder.Windows);

        var response = await client.PostAsJsonAsync("/api/cleanup", new CleanupRequestDto
        {
            Confirm = true,
            UseRecycleBin = true,
            Items = [new CleanupItemRequest
            {
                Path = Path.Combine(windowsRoot, "System32", "drivers", "etc", "hosts"),
                ExpectedSizeBytes = 10
            }]
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Validate_ReportsEligibilityWithoutDeleting()
    {
        using var client = CreateClient();
        var tempRoot = Path.GetTempPath();
        var tempFile = Path.Combine(tempRoot, $"sdc-validate-{Guid.NewGuid():N}.tmp");
        var info = new FileInfo(tempFile);
        File.WriteAllText(tempFile, "validation payload");
        info.Refresh();

        try
        {
            var response = await client.PostAsJsonAsync("/api/cleanup/validate", new CleanupRequestDto
            {
                Confirm = false,
                Items =
                [
                    new CleanupItemRequest
                    {
                        Path = tempFile,
                        ExpectedSizeBytes = info.Length,
                        ExpectedModifiedAtUtc = info.LastWriteTimeUtc
                    },
                    new CleanupItemRequest
                    {
                        Path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "win.ini"),
                        ExpectedSizeBytes = 10
                    }
                ]
            });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var payload = await response.Content.ReadFromJsonAsync<ApiResponse<CleanupValidationDto>>();
            Assert.NotNull(payload?.Data);
            Assert.Equal(1, payload.Data.ValidCount);
            Assert.Equal(1, payload.Data.InvalidCount);
            Assert.Contains(payload.Data.Items, i => i.Eligibility == nameof(CleanupEligibility.Eligible));
            Assert.Contains(payload.Data.Items, i => i.Eligibility == nameof(CleanupEligibility.Protected));
            Assert.True(File.Exists(tempFile));
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }

    [Fact]
    public async Task GetHistory_ReturnsOk()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/api/cleanup/history?limit=5");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<CleanupProgressDto>>>();
        Assert.NotNull(payload?.Data);
    }

    [Fact]
    public async Task GetUnknownCleanup_ReturnsNotFound()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/api/cleanup/000000000000000000000000");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
