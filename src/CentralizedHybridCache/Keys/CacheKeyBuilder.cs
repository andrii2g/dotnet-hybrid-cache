using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace CentralizedHybridCache;

public sealed class CacheKeyBuilder(
    IOptions<CentralizedHybridCacheOptions> options) : ICacheKeyBuilder
{
    private readonly CentralizedHybridCacheOptions _options = options.Value;

    public CacheKey FromParts(params object?[] parts)
    {
        ArgumentNullException.ThrowIfNull(parts);

        var normalizedParts = parts.Select(part => NormalizePart(part?.ToString() ?? "null"));
        return Build(normalizedParts);
    }

    public CacheKey FromUserInput(string scope, string userInput, params object?[] additionalParts)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scope);
        ArgumentNullException.ThrowIfNull(userInput);

        var normalizedInput = userInput.Trim().ToUpperInvariant();
        var hash = Sha256(normalizedInput);

        return FromParts([scope, "sha256", hash, .. additionalParts]);
    }

    public CacheKey FromHash(string scope, string stableValue, params object?[] additionalParts)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(stableValue);

        var hash = Sha256(stableValue);
        return FromParts([scope, "sha256", hash, .. additionalParts]);
    }

    private CacheKey Build(IEnumerable<string> normalizedParts)
    {
        var normalizedPartList = normalizedParts.ToArray();
        var prefix = NormalizePrefix(_options.KeyPrefix);
        if (prefix.Length == 0)
        {
            throw new InvalidOperationException("KeyPrefix cannot normalize to an empty string.");
        }

        var suffix = string.Join(':', normalizedPartList.Where(static part => part.Length > 0));
        var key = string.IsNullOrWhiteSpace(suffix) ? prefix : $"{prefix}:{suffix}";

        if (key.Length <= _options.MaximumKeyLength)
        {
            return new CacheKey(key);
        }

        var scope = normalizedPartList.FirstOrDefault(static part => part.Length > 0);
        var fallbackHash = Sha256(key);
        var fallback = string.IsNullOrWhiteSpace(scope)
            ? $"{prefix}:hashed:{fallbackHash}"
            : $"{prefix}:{scope}:hashed:{fallbackHash}";

        if (fallback.Length > _options.MaximumKeyLength)
        {
            throw new InvalidOperationException(
                $"Cache key exceeds the maximum key length of {_options.MaximumKeyLength} even after hashing.");
        }

        return new CacheKey(fallback);
    }

    private static string NormalizePart(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var normalized = value
            .Trim()
            .Replace(':', '_')
            .Replace('|', '_')
            .Replace('/', '_')
            .Replace('\\', '_')
            .ToLowerInvariant();

        return string.Join('-', normalized.Split(
            [' ', '\t', '\r', '\n'],
            StringSplitOptions.RemoveEmptyEntries));
    }

    private static string NormalizePrefix(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return string.Join(':', value
            .Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(NormalizePart)
            .Where(static part => part.Length > 0));
    }

    private static string Sha256(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
