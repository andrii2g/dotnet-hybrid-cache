using CentralizedHybridCache;

namespace CentralizedHybridCache.DemoApi.Products;

public sealed class ProductService(
    IAppCache cache,
    ICacheKeyBuilder keys,
    IProductRepository repository)
{
    public ValueTask<ProductDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return ValueTask.FromResult<ProductDto?>(null);
        }

        return cache.GetOrCreateNullableAsync(
            key: ProductCacheKeys.ById(keys, id),
            policyName: DemoCachePolicies.ProductsById,
            nullPolicyName: CachePolicyNames.NegativeShort,
            factory: token => repository.GetByIdAsync(id, token),
            tags:
            [
                ProductCacheTags.Products,
                ProductCacheTags.Product(id)
            ],
            cancellationToken: cancellationToken);
    }

    public ValueTask<IReadOnlyList<ProductDto>> GetByCategoryAsync(
        string category,
        int page,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(category))
        {
            return ValueTask.FromResult<IReadOnlyList<ProductDto>>([]);
        }

        page = Math.Max(page, 1);

        return cache.GetOrCreateAsync(
            key: ProductCacheKeys.ByCategory(keys, category, page),
            policyName: DemoCachePolicies.ProductsList,
            factory: token => repository.GetByCategoryAsync(category, page, token),
            tags:
            [
                ProductCacheTags.Products,
                ProductCacheTags.Category(category)
            ],
            cancellationToken: cancellationToken);
    }

    public async ValueTask UpdateAsync(ProductDto product, CancellationToken cancellationToken)
    {
        await repository.UpdateAsync(product, cancellationToken);

        await cache.RemoveAsync(ProductCacheKeys.ById(keys, product.Id), cancellationToken);
        await cache.RemoveByTagAsync(ProductCacheTags.Product(product.Id), cancellationToken);
        await cache.RemoveByTagAsync(ProductCacheTags.Category(product.Category), cancellationToken);
    }
}
