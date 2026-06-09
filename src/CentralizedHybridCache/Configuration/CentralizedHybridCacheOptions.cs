namespace CentralizedHybridCache;

public sealed class CentralizedHybridCacheOptions
{
    public const string SectionName = "CentralizedHybridCache";

    public string KeyPrefix { get; set; } = "app:v1";

    public int MaximumPayloadBytes { get; set; } = 1024 * 1024;

    public int MaximumKeyLength { get; set; } = 1024;

    public bool ThrowOnMissingPolicy { get; set; } = true;

    public CachePolicyOptions DefaultPolicy { get; set; } = new()
    {
        ExpirationSeconds = 300,
        LocalExpirationSeconds = 60
    };

    public Dictionary<string, CachePolicyOptions> Policies { get; set; } = [];
}
