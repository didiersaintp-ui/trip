using BuildingBlocks.Infrastructure.Caching;
using BuildingBlocks.Infrastructure.Database;
using BuildingBlocks.Infrastructure.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace BuildingBlocks.Infrastructure.Extensions;

/// <summary>
/// Extension methods for configuring infrastructure services
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Add PostgreSQL database context
    /// </summary>
    public static IServiceCollection AddPostgreSqlDbContext<TContext>(
        this IServiceCollection services,
        string connectionString,
        Action<DbContextOptionsBuilder>? optionsAction = null)
        where TContext : DbContext
    {
        services.AddDbContext<TContext>(options =>
        {
            options.UseNpgsql(connectionString, npgsqlOptions =>
            {
                npgsqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(30),
                    errorCodesToAdd: null);

                npgsqlOptions.CommandTimeout(30);
                npgsqlOptions.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
            });

            options.EnableSensitiveDataLogging(false);
            options.EnableDetailedErrors(true);

            optionsAction?.Invoke(options);
        });

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<TContext>());

        return services;
    }

    /// <summary>
    /// Add generic repository
    /// </summary>
    public static IServiceCollection AddRepository<TEntity>(
        this IServiceCollection services)
        where TEntity : BuildingBlocks.Common.Entities.BaseEntity
    {
        services.AddScoped<IRepository<TEntity>, Repository<TEntity>>();
        return services;
    }

    /// <summary>
    /// Add Redis cache
    /// </summary>
    public static IServiceCollection AddRedisCache(
        this IServiceCollection services,
        string connectionString,
        string? instanceName = null)
    {
        // Add Redis connection multiplexer
        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var configuration = ConfigurationOptions.Parse(connectionString);
            configuration.AbortOnConnectFail = false;
            configuration.ConnectRetry = 5;
            configuration.ConnectTimeout = 5000;
            configuration.SyncTimeout = 5000;

            return ConnectionMultiplexer.Connect(configuration);
        });

        // Add distributed cache
        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = connectionString;
            options.InstanceName = instanceName ?? "MaaS:";
        });

        // Add cache service
        services.AddSingleton<ICacheService, RedisCacheService>();

        return services;
    }

    /// <summary>
    /// Add health checks for infrastructure components
    /// </summary>
    public static IServiceCollection AddInfrastructureHealthChecks<TDbContext>(
        this IServiceCollection services)
        where TDbContext : DbContext
    {
        services.AddHealthChecks()
            .AddCommonInfrastructureHealthChecks<TDbContext>();

        return services;
    }

    /// <summary>
    /// Add all infrastructure services
    /// </summary>
    public static IServiceCollection AddInfrastructure<TDbContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        string dbConnectionString,
        string redisConnectionString)
        where TDbContext : DbContext
    {
        // Add database
        services.AddPostgreSqlDbContext<TDbContext>(dbConnectionString);

        // Add cache
        services.AddRedisCache(redisConnectionString);

        // Add health checks
        services.AddInfrastructureHealthChecks<TDbContext>();

        return services;
    }
}
