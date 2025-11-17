using BuildingBlocks.EventBus.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Retry;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace BuildingBlocks.EventBus.RabbitMQ;

/// <summary>
/// RabbitMQ implementation of the event bus
/// </summary>
public class RabbitMQEventBus : IEventBus, IDisposable
{
    private readonly RabbitMQConnection _connection;
    private readonly ILogger<RabbitMQEventBus> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly RabbitMQEventBusOptions _options;
    private readonly Dictionary<string, List<Type>> _eventHandlers;
    private readonly List<string> _subscribedEvents;
    private IModel? _consumerChannel;
    private string? _queueName;
    private bool _disposed;

    public RabbitMQEventBus(
        RabbitMQConnection connection,
        ILogger<RabbitMQEventBus> logger,
        IServiceProvider serviceProvider,
        IOptions<RabbitMQEventBusOptions> options)
    {
        _connection = connection ?? throw new ArgumentNullException(nameof(connection));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _options = options.Value ?? throw new ArgumentNullException(nameof(options));
        _eventHandlers = new Dictionary<string, List<Type>>();
        _subscribedEvents = new List<string>();
    }

    public async Task PublishAsync<TIntegrationEvent>(
        TIntegrationEvent @event,
        CancellationToken cancellationToken = default)
        where TIntegrationEvent : IntegrationEvent
    {
        if (!_connection.IsConnected)
        {
            _connection.TryConnect();
        }

        var eventName = @event.GetType().Name;

        _logger.LogInformation("Publishing event {EventName} with ID {EventId}", eventName, @event.Id);

        var policy = CreateRetryPolicy();

        using var channel = _connection.CreateChannel();

        channel.ExchangeDeclare(
            exchange: _options.ExchangeName,
            type: ExchangeType.Direct,
            durable: true,
            autoDelete: false);

        var message = JsonSerializer.Serialize(@event, new JsonSerializerOptions
        {
            WriteIndented = false,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        var body = Encoding.UTF8.GetBytes(message);

        await policy.ExecuteAsync(async ct =>
        {
            var properties = channel.CreateBasicProperties();
            properties.DeliveryMode = 2; // persistent
            properties.MessageId = @event.Id.ToString();
            properties.Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            properties.ContentType = "application/json";
            properties.Type = eventName;

            if (!string.IsNullOrEmpty(@event.CorrelationId))
            {
                properties.CorrelationId = @event.CorrelationId;
            }

            channel.BasicPublish(
                exchange: _options.ExchangeName,
                routingKey: eventName,
                mandatory: true,
                basicProperties: properties,
                body: body);

            _logger.LogInformation("Published event {EventName} with ID {EventId}", eventName, @event.Id);

            await Task.CompletedTask;
        }, cancellationToken);
    }

    public void Subscribe<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventHandler<TIntegrationEvent>
    {
        var eventName = typeof(TIntegrationEvent).Name;
        var handlerType = typeof(TIntegrationEventHandler);

        _logger.LogInformation("Subscribing to event {EventName} with handler {EventHandler}", eventName, handlerType.Name);

        if (!_eventHandlers.ContainsKey(eventName))
        {
            _eventHandlers[eventName] = new List<Type>();
        }

        if (_eventHandlers[eventName].Any(s => s == handlerType))
        {
            _logger.LogWarning(
                "Handler {EventHandler} is already registered for event {EventName}",
                handlerType.Name,
                eventName);
            return;
        }

        _eventHandlers[eventName].Add(handlerType);

        if (!_subscribedEvents.Contains(eventName))
        {
            if (_consumerChannel != null && _consumerChannel.IsOpen)
            {
                BindQueue(eventName);
            }
            _subscribedEvents.Add(eventName);
        }

        _logger.LogInformation("Subscribed to event {EventName} with handler {EventHandler}", eventName, handlerType.Name);
    }

    public void Unsubscribe<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventHandler<TIntegrationEvent>
    {
        var eventName = typeof(TIntegrationEvent).Name;
        var handlerType = typeof(TIntegrationEventHandler);

        _logger.LogInformation("Unsubscribing from event {EventName} with handler {EventHandler}", eventName, handlerType.Name);

        if (_eventHandlers.ContainsKey(eventName))
        {
            _eventHandlers[eventName].Remove(handlerType);

            if (_eventHandlers[eventName].Count == 0)
            {
                _eventHandlers.Remove(eventName);
                _subscribedEvents.Remove(eventName);

                if (_consumerChannel != null && _consumerChannel.IsOpen && !string.IsNullOrEmpty(_queueName))
                {
                    _consumerChannel.QueueUnbind(
                        queue: _queueName,
                        exchange: _options.ExchangeName,
                        routingKey: eventName);
                }
            }
        }

        _logger.LogInformation("Unsubscribed from event {EventName} with handler {EventHandler}", eventName, handlerType.Name);
    }

    public void StartConsuming()
    {
        if (!_connection.IsConnected)
        {
            _connection.TryConnect();
        }

        _consumerChannel = _connection.CreateChannel();

        _consumerChannel.ExchangeDeclare(
            exchange: _options.ExchangeName,
            type: ExchangeType.Direct,
            durable: true,
            autoDelete: false);

        _queueName = _consumerChannel.QueueDeclare(
            queue: _options.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null).QueueName;

        _consumerChannel.BasicQos(0, _options.PrefetchCount, false);

        var consumer = new AsyncEventingBasicConsumer(_consumerChannel);
        consumer.Received += OnMessageReceived;

        _consumerChannel.BasicConsume(
            queue: _queueName,
            autoAck: false,
            consumer: consumer);

        // Bind all already subscribed events
        foreach (var eventName in _subscribedEvents)
        {
            BindQueue(eventName);
        }

        _logger.LogInformation("RabbitMQ event bus started consuming messages from queue {QueueName}", _queueName);
    }

    public void StopConsuming()
    {
        _consumerChannel?.Close();
        _consumerChannel?.Dispose();
        _consumerChannel = null;

        _logger.LogInformation("RabbitMQ event bus stopped consuming messages");
    }

    private void BindQueue(string eventName)
    {
        if (_consumerChannel == null || !_consumerChannel.IsOpen || string.IsNullOrEmpty(_queueName))
        {
            return;
        }

        _consumerChannel.QueueBind(
            queue: _queueName,
            exchange: _options.ExchangeName,
            routingKey: eventName);

        _logger.LogInformation("Queue {QueueName} bound to event {EventName}", _queueName, eventName);
    }

    private async Task OnMessageReceived(object sender, BasicDeliverEventArgs eventArgs)
    {
        var eventName = eventArgs.RoutingKey;
        var message = Encoding.UTF8.GetString(eventArgs.Body.Span);

        _logger.LogInformation("Received event {EventName}: {Message}", eventName, message);

        try
        {
            await ProcessEvent(eventName, message);

            _consumerChannel?.BasicAck(eventArgs.DeliveryTag, multiple: false);

            _logger.LogInformation("Event {EventName} processed successfully", eventName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing event {EventName}: {Message}", eventName, message);

            // Reject and requeue the message
            _consumerChannel?.BasicNack(eventArgs.DeliveryTag, multiple: false, requeue: true);
        }
    }

    private async Task ProcessEvent(string eventName, string message)
    {
        if (!_eventHandlers.ContainsKey(eventName))
        {
            _logger.LogWarning("No handlers registered for event {EventName}", eventName);
            return;
        }

        using var scope = _serviceProvider.CreateScope();

        foreach (var handlerType in _eventHandlers[eventName])
        {
            var handler = scope.ServiceProvider.GetService(handlerType);

            if (handler == null)
            {
                _logger.LogWarning("Handler {HandlerType} could not be resolved", handlerType.Name);
                continue;
            }

            var eventType = handlerType.GetInterfaces()
                .First(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IIntegrationEventHandler<>))
                .GetGenericArguments()[0];

            var integrationEvent = JsonSerializer.Deserialize(message, eventType, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (integrationEvent == null)
            {
                _logger.LogWarning("Could not deserialize event {EventName}", eventName);
                continue;
            }

            var handleMethod = handlerType.GetMethod(nameof(IIntegrationEventHandler<IntegrationEvent>.HandleAsync));

            if (handleMethod != null)
            {
                await (Task)handleMethod.Invoke(handler, new[] { integrationEvent, CancellationToken.None })!;
            }
        }
    }

    private ResiliencePipeline CreateRetryPolicy()
    {
        return new ResiliencePipelineBuilder()
            .AddRetry(new RetryStrategyOptions
            {
                ShouldHandle = new PredicateBuilder().Handle<BrokerUnreachableException>().Handle<SocketException>(),
                MaxRetryAttempts = _options.RetryCount,
                Delay = TimeSpan.FromSeconds(2),
                BackoffType = DelayBackoffType.Exponential,
                OnRetry = args =>
                {
                    _logger.LogWarning("Could not publish event: {ExceptionMessage}. Retrying...", args.Outcome.Exception?.Message);
                    return default;
                }
            })
            .Build();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        StopConsuming();
        _connection?.Dispose();
    }
}

/// <summary>
/// Configuration options for RabbitMQ event bus
/// </summary>
public class RabbitMQEventBusOptions
{
    public const string SectionName = "RabbitMQ";

    /// <summary>
    /// RabbitMQ exchange name
    /// </summary>
    public string ExchangeName { get; set; } = "maas_event_bus";

    /// <summary>
    /// RabbitMQ queue name
    /// </summary>
    public string QueueName { get; set; } = string.Empty;

    /// <summary>
    /// Number of messages to prefetch
    /// </summary>
    public ushort PrefetchCount { get; set; } = 1;

    /// <summary>
    /// Number of retry attempts
    /// </summary>
    public int RetryCount { get; set; } = 5;
}
