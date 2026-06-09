namespace CentralizedHybridCache;

public interface ICacheKeyBuilder
{
    CacheKey FromParts(params object?[] parts);

    CacheKey FromUserInput(
        string scope,
        string userInput,
        params object?[] additionalParts);

    CacheKey FromHash(
        string scope,
        string stableValue,
        params object?[] additionalParts);
}
