using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CentralizedHybridCache.DemoApi.Tests;

public sealed class StampedeEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public StampedeEndpointTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(_ => { });
    }

    [Fact]
    public async Task StampedeEndpoint_ShouldFanInConcurrentRequestsToSingleRepositoryCall()
    {
        using var client = _factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        var reset = await client.PostAsync("/demo/reset", content: null, ct);
        reset.EnsureSuccessStatusCode();

        var result = await client.PostFromJsonAsync<object, StampedeResponse>(
            "/demo/stampede/1?concurrency=50",
            value: new { },
            cancellationToken: ct);

        Assert.NotNull(result);
        Assert.Equal(1, result.ProductId);
        Assert.Equal(50, result.ConcurrentRequests);
        Assert.Equal(1, result.RepositoryCalls);
        Assert.Equal(1, result.ExpectedRepositoryCallsWithStampedeProtection);
    }

    [Fact]
    public async Task HealthEndpoint_ShouldReturnOk()
    {
        using var client = _factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        var response = await client.GetAsync("/health", ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private sealed record StampedeResponse(
        int ProductId,
        int ConcurrentRequests,
        int RepositoryCalls,
        int ExpectedRepositoryCallsWithStampedeProtection);
}
