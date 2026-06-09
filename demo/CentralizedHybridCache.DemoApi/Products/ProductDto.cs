using System.ComponentModel;

namespace CentralizedHybridCache.DemoApi.Products;

[ImmutableObject(true)]
public sealed record ProductDto(
    int Id,
    string Name,
    decimal Price,
    string Category);
