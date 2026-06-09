namespace CentralizedHybridCache.DemoApi.Products;

public interface IProductRepository
{
    int CallCount { get; }

    ValueTask<ProductDto?> GetByIdAsync(int id, CancellationToken cancellationToken);

    ValueTask<IReadOnlyList<ProductDto>> GetByCategoryAsync(
        string category,
        int page,
        CancellationToken cancellationToken);

    ValueTask UpdateAsync(ProductDto product, CancellationToken cancellationToken);

    void ResetCounter();
}
