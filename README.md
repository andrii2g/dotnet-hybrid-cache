# dotnet-hybrid-cache

`dotnet-hybrid-cache` is a .NET 10 wrapper around Microsoft `HybridCache` that centralizes key generation, named policies, tag invalidation, and optional Redis-backed L2 caching.

The repository currently contains:
- `src/CentralizedHybridCache`
- `src/CentralizedHybridCache.StackExchangeRedis`
- `demo/CentralizedHybridCache.DemoApi`
- `tests`

## Quick start

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCentralizedHybridCache(builder.Configuration);
// or:
// builder.Services.AddCentralizedHybridCacheWithRedis(builder.Configuration);
```

Typical usage:

```csharp
public sealed class ProductService(
    IAppCache cache,
    ICacheKeyBuilder keys,
    IProductRepository repository)
{
    public ValueTask<ProductDto?> GetByIdAsync(int id, CancellationToken ct)
    {
        return cache.GetOrCreateNullableAsync(
            key: keys.FromParts("products", "by-id", id),
            policyName: "products.by-id",
            nullPolicyName: CachePolicyNames.NegativeShort,
            factory: token => repository.GetByIdAsync(id, token),
            tags: ["products", $"product:{id}"],
            cancellationToken: ct);
    }
}
```

## Features

- Safe cache key generation through `ICacheKeyBuilder`
- Named cache policies loaded from configuration
- Nullable result caching through explicit short-lived negative policies
- Key and tag invalidation helpers
- Optional `StackExchangeRedis` integration for L2 storage
- Minimal API demo with stampede protection and invalidation endpoints

## Demo

The demo API exposes:
- `GET /products/{id}`
- `GET /products?category=coffee&page=1`
- `PUT /products/{id}`
- `DELETE /cache/products/{id}`
- `DELETE /cache/tags/{tag}`
- `DELETE /cache/all`
- `GET /demo/stats`
- `POST /demo/reset`
- `POST /demo/stampede/{id}?concurrency=50`

Run it with:

```powershell
dotnet run --project demo/CentralizedHybridCache.DemoApi/CentralizedHybridCache.DemoApi.csproj
```

Redis is off by default in [appsettings.json](demo\CentralizedHybridCache.DemoApi\appsettings.json). Set `CentralizedHybridCache:Redis:Enabled=true` and provide a connection string to enable L2 caching.

## Current repo note

This environment currently requires a direct assembly reference from the demo and Redis test project to the built Redis integration assembly because local .NET SDK workload locator folders are incomplete. CI builds the Redis project first to satisfy that reference.

## Docs

- [Cache key guidelines](docs\cache-key-guidelines.md)
- [Cache policy guidelines](docs\cache-policy-guidelines.md)
- [Redis integration](docs\redis.md)
- [Invalidation](docs\invalidation.md)
