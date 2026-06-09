using CentralizedHybridCache;

namespace CentralizedHybridCache.DemoApi.Products;

public static class ProductCacheKeys
{
    public static CacheKey ById(ICacheKeyBuilder keys, int id)
    {
        return keys.FromParts("products", "by-id", id);
    }

    public static CacheKey ByCategory(ICacheKeyBuilder keys, string category, int page)
    {
        return keys.FromUserInput("products:by-category", category, "page", page);
    }
}
