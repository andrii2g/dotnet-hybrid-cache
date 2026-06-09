using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CentralizedHybridCache.DemoApi.Tests;

public sealed class ProductEndpointsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ProductEndpointsTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(_ => { });
    }

    [Fact]
    public async Task GetProduct_WhenProductExists_ShouldReturnProductAndCacheResult()
    {
        using var client = _factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        await ResetAsync(client, ct);

        var first = await client.GetAsync("/products/1", ct);
        var second = await client.GetAsync("/products/1", ct);
        var stats = await client.GetFromJsonAsync<DemoStatsResponse>("/demo/stats", ct);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.NotNull(stats);
        Assert.Equal(1, stats.RepositoryCalls);
    }

    [Fact]
    public async Task GetProduct_WhenProductDoesNotExist_ShouldCacheNegativeResult()
    {
        using var client = _factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        await ResetAsync(client, ct);

        var first = await client.GetAsync("/products/999", ct);
        var second = await client.GetAsync("/products/999", ct);
        var stats = await client.GetFromJsonAsync<DemoStatsResponse>("/demo/stats", ct);

        Assert.Equal(HttpStatusCode.NotFound, first.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
        Assert.NotNull(stats);
        Assert.Equal(1, stats.RepositoryCalls);
    }

    [Fact]
    public async Task UpdateProduct_ShouldInvalidateCachedProductById()
    {
        using var client = _factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        await ResetAsync(client, ct);

        _ = await client.GetAsync("/products/1", ct);
        var originalStats = await client.GetFromJsonAsync<DemoStatsResponse>("/demo/stats", ct);

        var response = await client.PutAsJsonAsync(
            "/products/1",
            new ProductRequest(1, "Coffee Grinder Pro", 89.99m, "coffee"),
            ct);

        var updated = await client.GetFromJsonAsync<ProductResponse>("/products/1", ct);
        var updatedStats = await client.GetFromJsonAsync<DemoStatsResponse>("/demo/stats", ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.NotNull(originalStats);
        Assert.NotNull(updated);
        Assert.NotNull(updatedStats);
        Assert.Equal(1, originalStats.RepositoryCalls);
        Assert.Equal("Coffee Grinder Pro", updated.Name);
        Assert.Equal(2, updatedStats.RepositoryCalls);
    }

    [Fact]
    public async Task DeleteCacheByTag_ShouldForceRepositoryFetchOnNextRequest()
    {
        using var client = _factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        await ResetAsync(client, ct);

        _ = await client.GetAsync("/products/1", ct);
        var firstStats = await client.GetFromJsonAsync<DemoStatsResponse>("/demo/stats", ct);

        var invalidate = await client.DeleteAsync("/cache/tags/products", ct);
        var secondRead = await client.GetAsync("/products/1", ct);
        var secondStats = await client.GetFromJsonAsync<DemoStatsResponse>("/demo/stats", ct);

        Assert.Equal(HttpStatusCode.NoContent, invalidate.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondRead.StatusCode);
        Assert.NotNull(firstStats);
        Assert.NotNull(secondStats);
        Assert.Equal(1, firstStats.RepositoryCalls);
        Assert.Equal(2, secondStats.RepositoryCalls);
    }

    [Fact]
    public async Task GetProductsByCategory_ShouldReturnPagedListAndCacheResult()
    {
        using var client = _factory.CreateClient();
        var ct = TestContext.Current.CancellationToken;

        await ResetAsync(client, ct);

        var first = await client.GetFromJsonAsync<ProductResponse[]>("/products?category=coffee&page=1", ct);
        var second = await client.GetFromJsonAsync<ProductResponse[]>("/products?category=coffee&page=1", ct);
        var stats = await client.GetFromJsonAsync<DemoStatsResponse>("/demo/stats", ct);

        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.NotNull(stats);
        Assert.Equal(2, first.Length);
        Assert.Equal(2, second.Length);
        Assert.Equal(1, stats.RepositoryCalls);
    }

    private static async Task ResetAsync(HttpClient client, CancellationToken cancellationToken)
    {
        var response = await client.PostAsync("/demo/reset", content: null, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private sealed record DemoStatsResponse(int RepositoryCalls, DateTimeOffset UtcNow);

    private sealed record ProductRequest(int Id, string Name, decimal Price, string Category);

    private sealed record ProductResponse(int Id, string Name, decimal Price, string Category);
}
