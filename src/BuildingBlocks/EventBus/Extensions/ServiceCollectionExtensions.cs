using BuildingBlocks.EventBus.Abstractions;
using BuildingBlocks.EventBus.RabbitMQ;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace BuildingBlocks.EventBus.Extensions;

/// <summary>
/// Extension methods for configuring event bus services
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Add RabbitMQ event bus to the service collection
    /// </summary>
    public static IServiceCollection AddRabbitMQEventBus(
        this IServiceCollection services,
        IConfiguration configuration,
        string connectionString)
    {
        // Configure options
        services.Configure<RabbitMQEventBusOptions>(
            configuration.GetSection(RabbitMQEventBusOptions.SectionName));

        // Register RabbitMQ connection factory
        services.AddSingleton<IConnectionFactory>(sp =>
        {
            var factory = new ConnectionFactory
            {
                Uri = new Uri(connectionString),
                DispatchConsumersAsync = true,
                AutomaticRecoveryEnabled = true,
                NetworkRecoveryInterval = TimeSpan.FromSeconds(10),
                TopologyRecoveryEnabled = true
            };

            return factory;
        });

        // Register RabbitMQ connection
        services.AddSingleton<RabbitMQConnection>(sp =>
        {
            var connectionFactory = sp.GetRequiredService<IConnectionFactory>();
            var logger = sp.GetRequiredService<ILogger<RabbitMQConnection>>();
            return new RabbitMQConnection(connectionFactory, logger, retryCount: 5);
        });

        // Register event bus
        services.AddSingleton<IEventBus, RabbitMQEventBus>();

        return services;
    }

    /// <summary>
    /// Add RabbitMQ event bus with custom connection factory configuration
    /// </summary>
    public static IServiceCollection AddRabbitMQEventBus(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<ConnectionFactory> configureConnectionFactory)
    {
        // Configure options
        services.Configure<RabbitMQEventBusOptions>(
            configuration.GetSection(RabbitMQEventBusOptions.SectionName));

        // Register RabbitMQ connection factory
        services.AddSingleton<IConnectionFactory>(sp =>
        {
            var factory = new ConnectionFactory
            {
                DispatchConsumersAsync = true,
                AutomaticRecoveryEnabled = true,
                NetworkRecoveryInterval = TimeSpan.FromSeconds(10),
                TopologyRecoveryEnabled = true
            };

            configureConnectionFactory(factory);

            return factory;
        });

        // Register RabbitMQ connection
        services.AddSingleton<RabbitMQConnection>(sp =>
        {
            var connectionFactory = sp.GetRequiredService<IConnectionFactory>();
            var logger = sp.GetRequiredService<ILogger<RabbitMQConnection>>();
            return new RabbitMQConnection(connectionFactory, logger, retryCount: 5);
        });

        // Register event bus
        services.AddSingleton<IEventBus, RabbitMQEventBus>();

        return services;
    }

    /// <summary>
    /// Add an integration event handler
    /// </summary>
    public static IServiceCollection AddIntegrationEventHandler<TIntegrationEvent, TIntegrationEventHandler>(
        this IServiceCollection services)
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : class, IIntegrationEventHandler<TIntegrationEvent>
    {
        services.AddTransient<TIntegrationEventHandler>();
        services.AddTransient<IIntegrationEventHandler<TIntegrationEvent>, TIntegrationEventHandler>();

        return services;
    }

    /// <summary>
    /// Subscribe to integration events on application startup
    /// </summary>
    public static IServiceCollection SubscribeToIntegrationEvent<TIntegrationEvent, TIntegrationEventHandler>(
        this IServiceCollection services)
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : class, IIntegrationEventHandler<TIntegrationEvent>
    {
        // Add the handler
        services.AddIntegrationEventHandler<TIntegrationEvent, TIntegrationEventHandler>();

        // Subscribe to the event
        services.AddSingleton<EventBusSubscription>(sp => new EventBusSubscription
        {
            EventType = typeof(TIntegrationEvent),
            HandlerType = typeof(TIntegrationEventHandler)
        });

        return services;
    }

    /// <summary>
    /// Configure event bus subscriptions
    /// </summary>
    public static void ConfigureEventBusSubscriptions(this IServiceProvider serviceProvider)
    {
        var eventBus = serviceProvider.GetRequiredService<IEventBus>();
        var subscriptions = serviceProvider.GetServices<EventBusSubscription>();

        foreach (var subscription in subscriptions)
        {
            var subscribeMethod = typeof(IEventBus)
                .GetMethod(nameof(IEventBus.Subscribe))!
                .MakeGenericMethod(subscription.EventType, subscription.HandlerType);

            subscribeMethod.Invoke(eventBus, null);
        }
    }
}

/// <summary>
/// Represents an event bus subscription
/// </summary>
public class EventBusSubscription
{
    public required Type EventType { get; init; }
    public required Type HandlerType { get; init; }
}
