using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CentralizedHybridCache;

public static class CentralizedHybridCacheServiceCollectionExtensions
{
    public static IServiceCollection AddCentralizedHybridCache(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var section = configuration.GetSection(CentralizedHybridCacheOptions.SectionName);
        var configuredOptions = section.Get<CentralizedHybridCacheOptions>() ?? new CentralizedHybridCacheOptions();

        services
            .AddOptions<CentralizedHybridCacheOptions>()
            .Bind(section)
            .ValidateOnStart();

        services.AddLogging();
        services.AddSingleton<IValidateOptions<CentralizedHybridCacheOptions>, CentralizedHybridCacheOptionsValidator>();

        services.AddHybridCache(hybridOptions =>
        {
            hybridOptions.MaximumPayloadBytes = configuredOptions.MaximumPayloadBytes;
            hybridOptions.MaximumKeyLength = configuredOptions.MaximumKeyLength;
            hybridOptions.DefaultEntryOptions = configuredOptions.DefaultPolicy.ToHybridOptions();
        });

        services.AddSingleton<ICacheKeyBuilder, CacheKeyBuilder>();
        services.AddSingleton<ICachePolicyProvider, ConfiguredCachePolicyProvider>();
        services.AddSingleton<IAppCache, AppCache>();

        return services;
    }
}
