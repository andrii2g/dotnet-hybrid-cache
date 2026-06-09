using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;

namespace CentralizedHybridCache;

public sealed class AppCache(
    HybridCache hybridCache,
    ICachePolicyProvider policyProvider,
    ILogger<AppCache> logger) : IAppCache
{
    private sealed record NullableCacheEnvelope<T>(bool HasValue, T? Value, DateTimeOffset? NullValidUntilUtc)
        where T : class;

    public async ValueTask<T> GetOrCreateAsync<T>(
        CacheKey key,
        string policyName,
        Func<CancellationToken, ValueTask<T>> factory,
        IEnumerable<string>? tags = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ThrowIfInvalid(key);

        var normalizedTags = NormalizeTags(tags);
        var options = policyProvider.Get(policyName);

        return await hybridCache.GetOrCreateAsync(
            key.Value,
            async token =>
            {
                logger.LogDebug("Cache miss. Executing factory for key '{CacheKey}'.", key.Value);
                return await factory(token);
            },
            options,
            normalizedTags,
            cancellationToken);
    }

    public async ValueTask<T?> GetOrCreateNullableAsync<T>(
        CacheKey key,
        string policyName,
        string nullPolicyName,
        Func<CancellationToken, ValueTask<T?>> factory,
        IEnumerable<string>? tags = null,
        CancellationToken cancellationToken = default)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(factory);
        ThrowIfInvalid(key);

        var normalizedTags = NormalizeTags(tags);
        var positiveOptions = policyProvider.Get(policyName);
        var negativeOptions = policyProvider.Get(nullPolicyName);

        var envelope = await hybridCache.GetOrCreateAsync(
            key.Value,
            async token =>
            {
                logger.LogDebug("Cache miss. Executing nullable factory for key '{CacheKey}'.", key.Value);
                var value = await factory(token);
                return value is null
                    ? new NullableCacheEnvelope<T>(false, null, DateTimeOffset.UtcNow.Add(GetNegativeLifetime(negativeOptions)))
                    : new NullableCacheEnvelope<T>(true, value, null);
            },
            positiveOptions,
            normalizedTags,
            cancellationToken);

        if (envelope.HasValue)
        {
            return envelope.Value;
        }

        if (envelope.NullValidUntilUtc is { } validUntilUtc && validUntilUtc > DateTimeOffset.UtcNow)
        {
            return null;
        }

        logger.LogDebug("Negative cache expired for key '{CacheKey}'. Removing stale marker.", key.Value);
        await hybridCache.RemoveAsync(key.Value, cancellationToken);

        return await GetOrCreateNullableAsync(
            key,
            policyName,
            nullPolicyName,
            factory,
            normalizedTags,
            cancellationToken);
    }

    public async ValueTask SetAsync<T>(
        CacheKey key,
        T value,
        string policyName,
        IEnumerable<string>? tags = null,
        CancellationToken cancellationToken = default)
    {
        ThrowIfInvalid(key);

        var normalizedTags = NormalizeTags(tags);
        var options = policyProvider.Get(policyName);

        await hybridCache.SetAsync(
            key.Value,
            value,
            options,
            normalizedTags,
            cancellationToken);
    }

    public ValueTask RemoveAsync(CacheKey key, CancellationToken cancellationToken = default)
    {
        ThrowIfInvalid(key);
        logger.LogDebug("Removing cache key '{CacheKey}'.", key.Value);
        return hybridCache.RemoveAsync(key.Value, cancellationToken);
    }

    public ValueTask RemoveByTagAsync(string tag, CancellationToken cancellationToken = default)
    {
        var normalizedTag = CacheTag.Normalize(tag);
        logger.LogDebug("Removing cache tag '{CacheTag}'.", normalizedTag);
        return hybridCache.RemoveByTagAsync(normalizedTag, cancellationToken);
    }

    public ValueTask RemoveByTagsAsync(
        IEnumerable<string> tags,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tags);

        var normalizedTags = tags.Select(CacheTag.Normalize).Distinct().ToArray();
        return hybridCache.RemoveByTagAsync(normalizedTags, cancellationToken);
    }

    public ValueTask RemoveAllAsync(CancellationToken cancellationToken = default)
    {
        logger.LogWarning("Removing all HybridCache entries by wildcard tag.");
        return hybridCache.RemoveByTagAsync(CacheTag.Wildcard, cancellationToken);
    }

    private static IReadOnlyCollection<string>? NormalizeTags(IEnumerable<string>? tags)
    {
        if (tags is null)
        {
            return null;
        }

        return tags.Select(CacheTag.Normalize).Distinct().ToArray();
    }

    private static void ThrowIfInvalid(CacheKey key)
    {
        if (string.IsNullOrWhiteSpace(key.Value))
        {
            throw new ArgumentException("Cache key cannot be empty.", nameof(key));
        }
    }

    private static TimeSpan GetNegativeLifetime(HybridCacheEntryOptions options)
    {
        var expiration = options.Expiration;
        return expiration.HasValue && expiration.Value > TimeSpan.Zero
            ? expiration.Value
            : TimeSpan.FromSeconds(1);
    }
}
