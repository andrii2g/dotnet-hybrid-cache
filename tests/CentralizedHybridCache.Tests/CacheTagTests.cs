namespace CentralizedHybridCache.Tests;

public sealed class CacheTagTests
{
    [Fact]
    public void CacheTag_ShouldNormalizeTag()
    {
        var tag = new CacheTag("  Products  ");

        Assert.Equal("products", tag.Value);
    }

    [Fact]
    public void CacheTag_ShouldRejectEmptyTag()
    {
        Assert.Throws<ArgumentException>(() => new CacheTag(" "));
    }

    [Fact]
    public void CacheTag_ShouldRejectWildcardForEntryTag()
    {
        Assert.Throws<ArgumentException>(() => new CacheTag(CacheTag.Wildcard));
    }
}
