using Microsoft.Extensions.Options;

namespace CentralizedHybridCache.Tests;

public sealed class ConfiguredCachePolicyProviderTests
{
    [Fact]
    public void Get_DefaultPolicy_ShouldReturnDefaultOptions()
    {
        var provider = CreateProvider();

        var result = provider.Get(CachePolicyNames.Default);

        Assert.Equal(TimeSpan.FromSeconds(300), result.Expiration);
        Assert.Equal(TimeSpan.FromSeconds(60), result.LocalCacheExpiration);
    }

    [Fact]
    public void Get_NamedPolicy_ShouldReturnNamedOptions()
    {
        var provider = CreateProvider(static options =>
        {
            options.Policies["products.by-id"] = new CachePolicyOptions
            {
                ExpirationSeconds = 900,
                LocalExpirationSeconds = 120
            };
        });

        var result = provider.Get("products.by-id");

        Assert.Equal(TimeSpan.FromSeconds(900), result.Expiration);
        Assert.Equal(TimeSpan.FromSeconds(120), result.LocalCacheExpiration);
    }

    [Fact]
    public void Get_MissingPolicy_WhenThrowEnabled_ShouldThrow()
    {
        var provider = CreateProvider();

        Assert.Throws<KeyNotFoundException>(() => provider.Get("missing"));
    }

    [Fact]
    public void Get_MissingPolicy_WhenThrowDisabled_ShouldReturnDefault()
    {
        var provider = CreateProvider(static options => options.ThrowOnMissingPolicy = false);

        var result = provider.Get("missing");

        Assert.Equal(TimeSpan.FromSeconds(300), result.Expiration);
        Assert.Equal(TimeSpan.FromSeconds(60), result.LocalCacheExpiration);
    }

    [Fact]
    public void Policy_WhenLocalExpirationGreaterThanExpiration_ShouldFailValidation()
    {
        var validator = new CentralizedHybridCacheOptionsValidator();
        var options = new CentralizedHybridCacheOptions
        {
            Policies =
            {
                ["bad"] = new CachePolicyOptions
                {
                    ExpirationSeconds = 5,
                    LocalExpirationSeconds = 10
                }
            }
        };

        var result = validator.Validate(null, options);

        Assert.False(result.Succeeded);
        Assert.Contains("LocalExpirationSeconds", result.FailureMessage, StringComparison.Ordinal);
    }

    private static ConfiguredCachePolicyProvider CreateProvider(Action<CentralizedHybridCacheOptions>? configure = null)
    {
        var options = new CentralizedHybridCacheOptions();
        configure?.Invoke(options);
        return new ConfiguredCachePolicyProvider(new StaticOptionsMonitor<CentralizedHybridCacheOptions>(options));
    }

    private sealed class StaticOptionsMonitor<T>(T currentValue) : IOptionsMonitor<T>
    {
        public T CurrentValue { get; } = currentValue;

        public T Get(string? name) => CurrentValue;

        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }
}
