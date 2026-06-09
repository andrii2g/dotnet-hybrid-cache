namespace CentralizedHybridCache;

public interface IAppCache
{
    ValueTask<T> GetOrCreateAsync<T>(
        CacheKey key,
        string policyName,
        Func<CancellationToken, ValueTask<T>> factory,
        IEnumerable<string>? tags = null,
        CancellationToken cancellationToken = default);

    ValueTask<T?> GetOrCreateNullableAsync<T>(
        CacheKey key,
        string policyName,
        string nullPolicyName,
        Func<CancellationToken, ValueTask<T?>> factory,
        IEnumerable<string>? tags = null,
        CancellationToken cancellationToken = default)
        where T : class;

    ValueTask SetAsync<T>(
        CacheKey key,
        T value,
        string policyName,
        IEnumerable<string>? tags = null,
        CancellationToken cancellationToken = default);

    ValueTask RemoveAsync(
        CacheKey key,
        CancellationToken cancellationToken = default);

    ValueTask RemoveByTagAsync(
        string tag,
        CancellationToken cancellationToken = default);

    ValueTask RemoveByTagsAsync(
        IEnumerable<string> tags,
        CancellationToken cancellationToken = default);

    ValueTask RemoveAllAsync(CancellationToken cancellationToken = default);
}
