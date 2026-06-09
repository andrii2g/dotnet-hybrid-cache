using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Options;

namespace CentralizedHybridCache;

public sealed class ConfiguredCachePolicyProvider(
    IOptionsMonitor<CentralizedHybridCacheOptions> options) : ICachePolicyProvider
{
    public HybridCacheEntryOptions Get(string policyName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(policyName);

        var current = options.CurrentValue;

        if (policyName.Equals(CachePolicyNames.Default, StringComparison.OrdinalIgnoreCase))
        {
            return current.DefaultPolicy.ToHybridOptions();
        }

        if (TryGetNamedPolicy(current.Policies, policyName, out var namedPolicy))
        {
            return namedPolicy.ToHybridOptions();
        }

        if (current.ThrowOnMissingPolicy)
        {
            throw new KeyNotFoundException($"Cache policy '{policyName}' is not configured.");
        }

        return current.DefaultPolicy.ToHybridOptions();
    }

    private static bool TryGetNamedPolicy(
        IReadOnlyDictionary<string, CachePolicyOptions> policies,
        string policyName,
        out CachePolicyOptions namedPolicy)
    {
        if (policies.TryGetValue(policyName, out namedPolicy!))
        {
            return true;
        }

        foreach (var pair in policies)
        {
            if (pair.Key.Equals(policyName, StringComparison.OrdinalIgnoreCase))
            {
                namedPolicy = pair.Value;
                return true;
            }
        }

        namedPolicy = null!;
        return false;
    }
}
