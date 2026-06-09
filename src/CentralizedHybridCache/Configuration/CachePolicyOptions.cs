using Microsoft.Extensions.Caching.Hybrid;

namespace CentralizedHybridCache;

public sealed class CachePolicyOptions
{
    public int ExpirationSeconds { get; set; }

    public int LocalExpirationSeconds { get; set; }

    public HybridCacheEntryOptions ToHybridOptions()
    {
        Validate();

        return new HybridCacheEntryOptions
        {
            Expiration = TimeSpan.FromSeconds(ExpirationSeconds),
            LocalCacheExpiration = TimeSpan.FromSeconds(LocalExpirationSeconds)
        };
    }

    public void Validate()
    {
        if (ExpirationSeconds <= 0)
        {
            throw new InvalidOperationException("ExpirationSeconds must be greater than zero.");
        }

        if (LocalExpirationSeconds <= 0)
        {
            throw new InvalidOperationException("LocalExpirationSeconds must be greater than zero.");
        }

        if (LocalExpirationSeconds > ExpirationSeconds)
        {
            throw new InvalidOperationException(
                "LocalExpirationSeconds should not be greater than ExpirationSeconds.");
        }
    }
}
