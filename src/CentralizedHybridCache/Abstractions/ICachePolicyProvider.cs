using Microsoft.Extensions.Caching.Hybrid;

namespace CentralizedHybridCache;

public interface ICachePolicyProvider
{
    HybridCacheEntryOptions Get(string policyName);
}
