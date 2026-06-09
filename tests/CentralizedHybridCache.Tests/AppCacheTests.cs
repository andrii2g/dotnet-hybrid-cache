using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CentralizedHybridCache.Tests;

public sealed class AppCacheTests
{
    [Fact]
    public async Task GetOrCreateAsync_RepeatedCalls_ShouldCallFactoryOnce()
    {
        using var scope = CreateScope();
        var cache = scope.ServiceProvider.GetRequiredService<IAppCache>();
        var keys = scope.ServiceProvider.GetRequiredService<ICacheKeyBuilder>();
        var key = keys.FromParts("products", "by-id", 1);
        var ct = TestContext.Current.CancellationToken;
        var factoryCalls = 0;

        var first = await cache.GetOrCreateAsync(
            key,
            CachePolicyNames.Short,
            token =>
            {
                factoryCalls++;
                return ValueTask.FromResult("value-1");
            },
            cancellationToken: ct);

        var second = await cache.GetOrCreateAsync(
            key,
            CachePolicyNames.Short,
            token =>
            {
                factoryCalls++;
                return ValueTask.FromResult("value-2");
            },
            cancellationToken: ct);

        Assert.Equal("value-1", first);
        Assert.Equal("value-1", second);
        Assert.Equal(1, factoryCalls);
    }

    [Fact]
    public async Task GetOrCreateAsync_ConcurrentCalls_ShouldCallFactoryOnce()
    {
        using var scope = CreateScope();
        var cache = scope.ServiceProvider.GetRequiredService<IAppCache>();
        var keys = scope.ServiceProvider.GetRequiredService<ICacheKeyBuilder>();
        var key = keys.FromParts("products", "stampede", 1);
        var ct = TestContext.Current.CancellationToken;
        var factoryCalls = 0;

        var tasks = Enumerable.Range(0, 50)
            .Select(_ => cache.GetOrCreateAsync(
                key,
                CachePolicyNames.Short,
                async token =>
                {
                    Interlocked.Increment(ref factoryCalls);
                    await Task.Delay(25, token);
                    return "shared";
                },
                cancellationToken: ct).AsTask())
            .ToArray();

        var results = await Task.WhenAll(tasks);

        Assert.All(results, result => Assert.Equal("shared", result));
        Assert.Equal(1, factoryCalls);
    }

    [Fact]
    public async Task RemoveAsync_ShouldInvalidateKey()
    {
        using var scope = CreateScope();
        var cache = scope.ServiceProvider.GetRequiredService<IAppCache>();
        var keys = scope.ServiceProvider.GetRequiredService<ICacheKeyBuilder>();
        var key = keys.FromParts("products", "remove", 1);
        var ct = TestContext.Current.CancellationToken;
        var factoryCalls = 0;

        _ = await cache.GetOrCreateAsync(key, CachePolicyNames.Short, _ =>
        {
            factoryCalls++;
            return ValueTask.FromResult("value-1");
        }, cancellationToken: ct);

        _ = await cache.GetOrCreateAsync(key, CachePolicyNames.Short, _ =>
        {
            factoryCalls++;
            return ValueTask.FromResult("value-2");
        }, cancellationToken: ct);

        await cache.RemoveAsync(key, ct);

        var third = await cache.GetOrCreateAsync(key, CachePolicyNames.Short, _ =>
        {
            factoryCalls++;
            return ValueTask.FromResult("value-3");
        }, cancellationToken: ct);

        Assert.Equal("value-3", third);
        Assert.Equal(2, factoryCalls);
    }

    [Fact]
    public async Task RemoveByTagAsync_ShouldTreatTaggedEntryAsMissAfterInvalidation()
    {
        using var scope = CreateScope();
        var cache = scope.ServiceProvider.GetRequiredService<IAppCache>();
        var keys = scope.ServiceProvider.GetRequiredService<ICacheKeyBuilder>();
        var key = keys.FromParts("products", "tagged", 1);
        var ct = TestContext.Current.CancellationToken;
        var factoryCalls = 0;

        _ = await cache.GetOrCreateAsync(key, CachePolicyNames.Short, _ =>
        {
            factoryCalls++;
            return ValueTask.FromResult("value-1");
        }, tags: ["products"], cancellationToken: ct);

        await cache.RemoveByTagAsync("products", ct);

        var result = await cache.GetOrCreateAsync(key, CachePolicyNames.Short, _ =>
        {
            factoryCalls++;
            return ValueTask.FromResult("value-2");
        }, tags: ["products"], cancellationToken: ct);

        Assert.Equal("value-2", result);
        Assert.Equal(2, factoryCalls);
    }

    [Fact]
    public async Task GetOrCreateNullableAsync_WhenFactoryReturnsNull_ShouldUseNegativePolicy()
    {
        using var scope = CreateScope();
        var cache = scope.ServiceProvider.GetRequiredService<IAppCache>();
        var keys = scope.ServiceProvider.GetRequiredService<ICacheKeyBuilder>();
        var key = keys.FromParts("products", "nullable", 1);
        var ct = TestContext.Current.CancellationToken;
        var factoryCalls = 0;

        var first = await cache.GetOrCreateNullableAsync(
            key,
            CachePolicyNames.Long,
            CachePolicyNames.NegativeShort,
            _ =>
            {
                factoryCalls++;
                return ValueTask.FromResult<string?>(null);
            },
            cancellationToken: ct);

        var second = await cache.GetOrCreateNullableAsync(
            key,
            CachePolicyNames.Long,
            CachePolicyNames.NegativeShort,
            _ =>
            {
                factoryCalls++;
                return ValueTask.FromResult<string?>(null);
            },
            cancellationToken: ct);

        Assert.Null(first);
        Assert.Null(second);
        Assert.Equal(1, factoryCalls);
    }

    [Fact]
    public async Task GetOrCreateNullableAsync_WhenNegativeEntryExpires_ShouldExecuteFactoryAgain()
    {
        using var scope = CreateScope();
        var cache = scope.ServiceProvider.GetRequiredService<IAppCache>();
        var keys = scope.ServiceProvider.GetRequiredService<ICacheKeyBuilder>();
        var key = keys.FromParts("products", "nullable-expiry", 1);
        var ct = TestContext.Current.CancellationToken;
        var factoryCalls = 0;

        _ = await cache.GetOrCreateNullableAsync(
            key,
            CachePolicyNames.Long,
            CachePolicyNames.NegativeShort,
            _ =>
            {
                factoryCalls++;
                return ValueTask.FromResult<string?>(null);
            },
            cancellationToken: ct);

        await Task.Delay(1100, ct);

        _ = await cache.GetOrCreateNullableAsync(
            key,
            CachePolicyNames.Long,
            CachePolicyNames.NegativeShort,
            _ =>
            {
                factoryCalls++;
                return ValueTask.FromResult<string?>(null);
            },
            cancellationToken: ct);

        Assert.Equal(2, factoryCalls);
    }

    [Fact]
    public async Task SetAsync_ShouldStoreValueUsingNamedPolicy()
    {
        using var scope = CreateScope();
        var cache = scope.ServiceProvider.GetRequiredService<IAppCache>();
        var keys = scope.ServiceProvider.GetRequiredService<ICacheKeyBuilder>();
        var key = keys.FromParts("products", "set", 1);
        var ct = TestContext.Current.CancellationToken;
        var factoryCalls = 0;

        await cache.SetAsync(key, "preset", CachePolicyNames.Short, tags: ["products"], cancellationToken: ct);

        var result = await cache.GetOrCreateAsync(key, CachePolicyNames.Short, _ =>
        {
            factoryCalls++;
            return ValueTask.FromResult("from-factory");
        }, tags: ["products"], cancellationToken: ct);

        Assert.Equal("preset", result);
        Assert.Equal(0, factoryCalls);
    }

    [Fact]
    public async Task RemoveByTagsAsync_ShouldInvalidateEntriesForAnySpecifiedTag()
    {
        using var scope = CreateScope();
        var cache = scope.ServiceProvider.GetRequiredService<IAppCache>();
        var keys = scope.ServiceProvider.GetRequiredService<ICacheKeyBuilder>();
        var firstKey = keys.FromParts("products", "category", 1);
        var secondKey = keys.FromParts("products", "category", 2);
        var ct = TestContext.Current.CancellationToken;
        var firstCalls = 0;
        var secondCalls = 0;

        _ = await cache.GetOrCreateAsync(firstKey, CachePolicyNames.Short, _ =>
        {
            firstCalls++;
            return ValueTask.FromResult("first-1");
        }, tags: ["products", "category:a"], cancellationToken: ct);

        _ = await cache.GetOrCreateAsync(secondKey, CachePolicyNames.Short, _ =>
        {
            secondCalls++;
            return ValueTask.FromResult("second-1");
        }, tags: ["products", "category:b"], cancellationToken: ct);

        await cache.RemoveByTagsAsync(["category:a", "category:b"], ct);

        var first = await cache.GetOrCreateAsync(firstKey, CachePolicyNames.Short, _ =>
        {
            firstCalls++;
            return ValueTask.FromResult("first-2");
        }, tags: ["products", "category:a"], cancellationToken: ct);

        var second = await cache.GetOrCreateAsync(secondKey, CachePolicyNames.Short, _ =>
        {
            secondCalls++;
            return ValueTask.FromResult("second-2");
        }, tags: ["products", "category:b"], cancellationToken: ct);

        Assert.Equal("first-2", first);
        Assert.Equal("second-2", second);
        Assert.Equal(2, firstCalls);
        Assert.Equal(2, secondCalls);
    }

    [Fact]
    public async Task RemoveByTagsAsync_ShouldNormalizeAndDeduplicateTags()
    {
        using var scope = CreateScope();
        var cache = scope.ServiceProvider.GetRequiredService<IAppCache>();
        var keys = scope.ServiceProvider.GetRequiredService<ICacheKeyBuilder>();
        var key = keys.FromParts("products", "dedupe", 1);
        var ct = TestContext.Current.CancellationToken;
        var factoryCalls = 0;

        _ = await cache.GetOrCreateAsync(key, CachePolicyNames.Short, _ =>
        {
            factoryCalls++;
            return ValueTask.FromResult("value-1");
        }, tags: ["products"], cancellationToken: ct);

        await cache.RemoveByTagsAsync([" Products ", "products", "PRODUCTS"], ct);

        var result = await cache.GetOrCreateAsync(key, CachePolicyNames.Short, _ =>
        {
            factoryCalls++;
            return ValueTask.FromResult("value-2");
        }, tags: ["products"], cancellationToken: ct);

        Assert.Equal("value-2", result);
        Assert.Equal(2, factoryCalls);
    }

    [Fact]
    public async Task RemoveAllAsync_ShouldUseWildcardInternally()
    {
        using var scope = CreateScope();
        var cache = scope.ServiceProvider.GetRequiredService<IAppCache>();
        var keys = scope.ServiceProvider.GetRequiredService<ICacheKeyBuilder>();
        var key = keys.FromParts("products", "all", 1);
        var ct = TestContext.Current.CancellationToken;
        var factoryCalls = 0;

        _ = await cache.GetOrCreateAsync(key, CachePolicyNames.Short, _ =>
        {
            factoryCalls++;
            return ValueTask.FromResult("value-1");
        }, tags: ["products"], cancellationToken: ct);

        await cache.RemoveAllAsync(ct);

        var result = await cache.GetOrCreateAsync(key, CachePolicyNames.Short, _ =>
        {
            factoryCalls++;
            return ValueTask.FromResult("value-2");
        }, tags: ["products"], cancellationToken: ct);

        Assert.Equal("value-2", result);
        Assert.Equal(2, factoryCalls);
    }

    [Fact]
    public async Task AppCache_WhenDefaultCacheKeyPassed_ShouldThrow()
    {
        using var scope = CreateScope();
        var cache = scope.ServiceProvider.GetRequiredService<IAppCache>();
        var ct = TestContext.Current.CancellationToken;

        var exception = await Assert.ThrowsAsync<ArgumentException>(async () =>
            await cache.GetOrCreateAsync(default, CachePolicyNames.Short, _ => ValueTask.FromResult("value"), cancellationToken: ct));

        Assert.Contains("Cache key cannot be empty", exception.Message, StringComparison.Ordinal);
    }

    private static IServiceScope CreateScope()
    {
        var settings = new Dictionary<string, string?>
        {
            [$"{CentralizedHybridCacheOptions.SectionName}:KeyPrefix"] = "app:v1",
            [$"{CentralizedHybridCacheOptions.SectionName}:MaximumPayloadBytes"] = "1048576",
            [$"{CentralizedHybridCacheOptions.SectionName}:MaximumKeyLength"] = "1024",
            [$"{CentralizedHybridCacheOptions.SectionName}:ThrowOnMissingPolicy"] = "true",
            [$"{CentralizedHybridCacheOptions.SectionName}:DefaultPolicy:ExpirationSeconds"] = "60",
            [$"{CentralizedHybridCacheOptions.SectionName}:DefaultPolicy:LocalExpirationSeconds"] = "60",
            [$"{CentralizedHybridCacheOptions.SectionName}:Policies:short:ExpirationSeconds"] = "30",
            [$"{CentralizedHybridCacheOptions.SectionName}:Policies:short:LocalExpirationSeconds"] = "30",
            [$"{CentralizedHybridCacheOptions.SectionName}:Policies:long:ExpirationSeconds"] = "60",
            [$"{CentralizedHybridCacheOptions.SectionName}:Policies:long:LocalExpirationSeconds"] = "60",
            [$"{CentralizedHybridCacheOptions.SectionName}:Policies:negative.short:ExpirationSeconds"] = "0",
            [$"{CentralizedHybridCacheOptions.SectionName}:Policies:negative.short:LocalExpirationSeconds"] = "0"
        };

        // Use a very short negative cache policy so expiry tests stay fast.
        settings[$"{CentralizedHybridCacheOptions.SectionName}:Policies:negative.short:ExpirationSeconds"] = "1";
        settings[$"{CentralizedHybridCacheOptions.SectionName}:Policies:negative.short:LocalExpirationSeconds"] = "1";

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        var services = new ServiceCollection();
        services.AddCentralizedHybridCache(configuration);
        var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });
        return provider.CreateScope();
    }
}
