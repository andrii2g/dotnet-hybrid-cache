# Cache Policy Guidelines

Policies are named TTL presets configured under `CentralizedHybridCache:Policies`.

Recommended shape:
- `short`: volatile data, seconds to a minute
- `medium`: common read paths, a few minutes
- `long`: stable reference data
- `negative.short`: short-lived null or missing-value caching
- feature-specific policies such as `products.by-id`

Guidelines:
- Keep `LocalExpirationSeconds` shorter than `ExpirationSeconds`.
- Use explicit feature policies for important workloads instead of reusing only generic policies.
- Use `negative.short` for nullable results to avoid long-lived misses.
- Leave `ThrowOnMissingPolicy` enabled in production-oriented apps so misconfiguration fails fast.
