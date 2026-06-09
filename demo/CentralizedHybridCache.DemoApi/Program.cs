using CentralizedHybridCache;
using CentralizedHybridCache.DemoApi.Products;
using CentralizedHybridCache.StackExchangeRedis;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCentralizedHybridCacheWithRedis(builder.Configuration);

builder.Services.AddSingleton<IProductRepository, ProductRepository>();
builder.Services.AddScoped<ProductService>();

var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapGet("/products/{id:int}", async (
    int id,
    ProductService products,
    CancellationToken cancellationToken) =>
{
    var product = await products.GetByIdAsync(id, cancellationToken);

    return product is null
        ? Results.NotFound()
        : Results.Ok(product);
});

app.MapGet("/products", async (
    string category,
    int? page,
    ProductService products,
    CancellationToken cancellationToken) =>
{
    var result = await products.GetByCategoryAsync(
        category,
        page.GetValueOrDefault(1),
        cancellationToken);

    return Results.Ok(result);
});

app.MapPut("/products/{id:int}", async (
    int id,
    ProductDto request,
    ProductService products,
    CancellationToken cancellationToken) =>
{
    if (id != request.Id)
    {
        return Results.BadRequest("Route id and body id must match.");
    }

    await products.UpdateAsync(request, cancellationToken);
    return Results.NoContent();
});

app.MapDelete("/cache/products/{id:int}", async (
    int id,
    IAppCache cache,
    ICacheKeyBuilder keys,
    CancellationToken cancellationToken) =>
{
    await cache.RemoveAsync(ProductCacheKeys.ById(keys, id), cancellationToken);
    return Results.NoContent();
});

app.MapDelete("/cache/tags/{tag}", async (
    string tag,
    IAppCache cache,
    CancellationToken cancellationToken) =>
{
    await cache.RemoveByTagAsync(tag, cancellationToken);
    return Results.NoContent();
});

app.MapDelete("/cache/all", async (
    IAppCache cache,
    CancellationToken cancellationToken) =>
{
    await cache.RemoveAllAsync(cancellationToken);
    return Results.NoContent();
});

app.MapGet("/demo/stats", (IProductRepository repository) =>
{
    return Results.Ok(new
    {
        repositoryCalls = repository.CallCount,
        utcNow = DateTimeOffset.UtcNow
    });
});

app.MapPost("/demo/reset", async (
    IProductRepository repository,
    IAppCache cache,
    CancellationToken cancellationToken) =>
{
    repository.ResetCounter();
    await cache.RemoveAllAsync(cancellationToken);
    return Results.NoContent();
});

app.MapPost("/demo/stampede/{id:int}", async (
    int id,
    int? concurrency,
    ProductService products,
    IProductRepository repository,
    IAppCache cache,
    ICacheKeyBuilder keys,
    CancellationToken cancellationToken) =>
{
    var concurrentRequests = Math.Clamp(concurrency.GetValueOrDefault(100), 1, 1000);

    await cache.RemoveAsync(ProductCacheKeys.ById(keys, id), cancellationToken);
    repository.ResetCounter();

    var tasks = Enumerable
        .Range(0, concurrentRequests)
        .Select(_ => products.GetByIdAsync(id, cancellationToken).AsTask());

    await Task.WhenAll(tasks);

    return Results.Ok(new
    {
        productId = id,
        concurrentRequests,
        repositoryCalls = repository.CallCount,
        expectedRepositoryCallsWithStampedeProtection = 1
    });
});

app.Run();

public partial class Program;
