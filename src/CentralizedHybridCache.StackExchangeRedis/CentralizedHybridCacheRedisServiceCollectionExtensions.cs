using CentralizedHybridCache;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CentralizedHybridCache.StackExchangeRedis;

public static class CentralizedHybridCacheRedisServiceCollectionExtensions
{
    public static IServiceCollection AddCentralizedHybridCacheWithRedis(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var redisOptions = configuration
            .GetSection(CentralizedHybridCacheRedisOptions.SectionName)
            .Get<CentralizedHybridCacheRedisOptions>()
            ?? new CentralizedHybridCacheRedisOptions();

        if (!redisOptions.Enabled)
        {
            services.AddCentralizedHybridCache(configuration);
            return services;
        }

        var connectionString = redisOptions.Configuration;

        if (string.IsNullOrWhiteSpace(connectionString) &&
            !string.IsNullOrWhiteSpace(redisOptions.ConnectionStringName))
        {
            connectionString = configuration.GetConnectionString(redisOptions.ConnectionStringName);
        }

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Redis is enabled, but no Redis connection string was configured. " +
                "Set CentralizedHybridCache:Redis:Configuration or the configured ConnectionStrings entry.");
        }

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = connectionString;
            options.InstanceName = redisOptions.InstanceName;
        });

        services.AddCentralizedHybridCache(configuration);

        return services;
    }
}
