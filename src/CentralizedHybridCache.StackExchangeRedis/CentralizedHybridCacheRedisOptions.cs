namespace CentralizedHybridCache.StackExchangeRedis;

public sealed class CentralizedHybridCacheRedisOptions
{
    public const string SectionName = "CentralizedHybridCache:Redis";

    public bool Enabled { get; set; }

    public string? Configuration { get; set; }

    public string? ConnectionStringName { get; set; } = "Redis";

    public string? InstanceName { get; set; }
}
