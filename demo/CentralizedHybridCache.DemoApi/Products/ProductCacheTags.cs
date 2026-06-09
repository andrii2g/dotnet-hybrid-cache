namespace CentralizedHybridCache.DemoApi.Products;

public static class ProductCacheTags
{
    public const string Products = "products";

    public static string Product(int id) => $"product:{id}";

    public static string Category(string category)
    {
        return $"products:category:{category.Trim().ToLowerInvariant()}";
    }
}
