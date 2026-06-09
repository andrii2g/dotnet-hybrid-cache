using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CentralizedHybridCache.StackExchangeRedis.Tests;

public sealed class RedisRegistrationTests
{
    [Fact]
    public void AddCentralizedHybridCacheWithRedis_WhenEnabledAndConnectionStringMissing_ShouldThrow()
    {
        var configuration = CreateConfiguration(new Dictionary<string, string?>
        {
            [$"{CentralizedHybridCacheOptions.SectionName}:Redis:Enabled"] = "true"
        });

        var services = new ServiceCollection();

        var exception = Assert.Throws<InvalidOperationException>(
            () => services.AddCentralizedHybridCacheWithRedis(configuration));

        Assert.Contains("Redis is enabled", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AddCentralizedHybridCacheWithRedis_WhenDisabled_ShouldRegisterCoreWithoutRedis()
    {
        var configuration = CreateConfiguration(new Dictionary<string, string?>
        {
            [$"{CentralizedHybridCacheOptions.SectionName}:Redis:Enabled"] = "false"
        });

        var services = new ServiceCollection();
        services.AddCentralizedHybridCacheWithRedis(configuration);

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });

        Assert.NotNull(provider.GetRequiredService<IAppCache>());
        Assert.NotNull(provider.GetRequiredService<ICacheKeyBuilder>());
        Assert.Null(provider.GetService<IDistributedCache>());
    }

    [Fact]
    public void AddCentralizedHybridCacheWithRedis_WhenConfigured_ShouldRegisterServices()
    {
        var configuration = CreateConfiguration(new Dictionary<string, string?>
        {
            [$"{CentralizedHybridCacheOptions.SectionName}:Redis:Enabled"] = "true",
            [$"{CentralizedHybridCacheOptions.SectionName}:Redis:Configuration"] = "localhost:6379",
            [$"{CentralizedHybridCacheOptions.SectionName}:Redis:InstanceName"] = "demo:"
        });

        var services = new ServiceCollection();
        services.AddCentralizedHybridCacheWithRedis(configuration);

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });

        Assert.NotNull(provider.GetRequiredService<IAppCache>());
        Assert.NotNull(provider.GetRequiredService<ICacheKeyBuilder>());
        Assert.NotNull(provider.GetRequiredService<IDistributedCache>());
    }

    private static IConfiguration CreateConfiguration(Dictionary<string, string?> values)
    {
        values.TryAdd($"{CentralizedHybridCacheOptions.SectionName}:KeyPrefix", "app:v1");
        values.TryAdd($"{CentralizedHybridCacheOptions.SectionName}:MaximumPayloadBytes", "1048576");
        values.TryAdd($"{CentralizedHybridCacheOptions.SectionName}:MaximumKeyLength", "1024");
        values.TryAdd($"{CentralizedHybridCacheOptions.SectionName}:ThrowOnMissingPolicy", "true");
        values.TryAdd($"{CentralizedHybridCacheOptions.SectionName}:DefaultPolicy:ExpirationSeconds", "60");
        values.TryAdd($"{CentralizedHybridCacheOptions.SectionName}:DefaultPolicy:LocalExpirationSeconds", "60");

        return new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();
    }
}
