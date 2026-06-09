using System.Net;
using System.Net.Http.Json;
namespace CentralizedHybridCache.DemoApi.Tests;

public sealed class StampedeEndpointTests : IClassFixture<DemoApiFactory>
{
    private readonly DemoApiFactory _factory;

    public StampedeEndpointTests(DemoApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task StampedeEndpoint_ShouldFanInConcurrentRequestsToSingleRepositoryCall()
    {
        using var client = _factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        var reset = await client.PostAsync("/demo/reset", content: null, ct);
        reset.EnsureSuccessStatusCode();

        var response = await client.PostAsJsonAsync(
            "/demo/stampede/1?concurrency=50",
            value: new { },
            cancellationToken: ct);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<StampedeResponse>(ct);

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
