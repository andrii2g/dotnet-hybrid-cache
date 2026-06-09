using System.Collections.Concurrent;

namespace CentralizedHybridCache.DemoApi.Products;

public sealed class ProductRepository : IProductRepository
{
    private readonly ConcurrentDictionary<int, ProductDto> _products = new([
        new KeyValuePair<int, ProductDto>(1, new ProductDto(1, "Coffee Grinder", 79.99m, "coffee")),
        new KeyValuePair<int, ProductDto>(2, new ProductDto(2, "Espresso Machine", 499.99m, "coffee")),
        new KeyValuePair<int, ProductDto>(3, new ProductDto(3, "Kettle", 39.99m, "kitchen")),
        new KeyValuePair<int, ProductDto>(4, new ProductDto(4, "Chef Knife", 129.99m, "kitchen"))
    ]);

    private int _callCount;

    public int CallCount => _callCount;

    public async ValueTask<ProductDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _callCount);
        await Task.Delay(250, cancellationToken);

        return _products.TryGetValue(id, out var product)
            ? product
            : null;
    }

    public async ValueTask<IReadOnlyList<ProductDto>> GetByCategoryAsync(
        string category,
        int page,
        CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _callCount);
        await Task.Delay(250, cancellationToken);

        return _products.Values
            .Where(product => product.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
            .OrderBy(product => product.Id)
            .Skip((page - 1) * 10)
            .Take(10)
            .ToArray();
    }

    public ValueTask UpdateAsync(ProductDto product, CancellationToken cancellationToken)
    {
        _products[product.Id] = product;
        return ValueTask.CompletedTask;
    }

    public void ResetCounter()
    {
        Interlocked.Exchange(ref _callCount, 0);
    }
}
