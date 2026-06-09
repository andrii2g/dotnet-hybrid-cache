using Microsoft.Extensions.Options;

namespace CentralizedHybridCache.Tests;

public sealed class CacheKeyBuilderTests
{
    private static CacheKeyBuilder CreateBuilder(Action<CentralizedHybridCacheOptions>? configure = null)
    {
        var options = new CentralizedHybridCacheOptions();
        configure?.Invoke(options);
        return new CacheKeyBuilder(Options.Create(options));
    }

    [Fact]
    public void FromParts_ShouldPrefixAndNormalizeParts()
    {
        var builder = CreateBuilder();

        var key = builder.FromParts("Products", "By Id", 42);

        Assert.Equal("app:v1:products:by-id:42", key.Value);
    }

    [Fact]
    public void FromParts_ShouldReplaceDelimiters()
    {
        var builder = CreateBuilder();

        var key = builder.FromParts("Products:North/West", @"By\Id");

        Assert.Equal("app:v1:products_north_west:by_id", key.Value);
        Assert.DoesNotContain("north/west", key.Value);
        Assert.DoesNotContain(@"\", key.Value);
    }

    [Fact]
    public void FromUserInput_ShouldHashUserInput()
    {
        var builder = CreateBuilder();

        var key = builder.FromUserInput("search", "DROP TABLE Products");

        Assert.StartsWith("app:v1:search:sha256:", key.Value, StringComparison.Ordinal);
        Assert.DoesNotContain("drop", key.Value, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("table", key.Value, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("products", key.Value, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void FromParts_WhenKeyTooLong_ShouldFallbackToHashedKey()
    {
        var builder = CreateBuilder(static options => options.MaximumKeyLength = 32);

        var key = builder.FromParts("products", new string('x', 100));

        Assert.Contains(":hashed:", key.Value, StringComparison.Ordinal);
        Assert.True(key.Value.Length <= 32);
    }

    [Fact]
    public void FromParts_WhenFallbackStillTooLong_ShouldThrow()
    {
        var builder = CreateBuilder(static options => options.MaximumKeyLength = 8);

        var exception = Assert.Throws<InvalidOperationException>(() => builder.FromParts("products", "value"));

        Assert.Contains("maximum key length", exception.Message, StringComparison.OrdinalIgnoreCase);
    }
}
