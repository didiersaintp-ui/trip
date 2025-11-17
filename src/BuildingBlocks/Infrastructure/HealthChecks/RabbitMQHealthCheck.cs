using Microsoft.Extensions.Diagnostics.HealthChecks;
using RabbitMQ.Client;

namespace BuildingBlocks.Infrastructure.HealthChecks;

/// <summary>
/// Health check for RabbitMQ connectivity
/// </summary>
public class RabbitMQHealthCheck : IHealthCheck
{
    private readonly IConnectionFactory _connectionFactory;

    public RabbitMQHealthCheck(IConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
    }

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection = _connectionFactory.CreateConnection();

            if (!connection.IsOpen)
            {
                return Task.FromResult(HealthCheckResult.Unhealthy(
                    "RabbitMQ connection could not be established.",
                    data: new Dictionary<string, object>
                    {
                        { "is_open", false }
                    }));
            }

            using var channel = connection.CreateModel();

            var data = new Dictionary<string, object>
            {
                { "is_open", connection.IsOpen },
                { "endpoint", connection.Endpoint.ToString() },
                { "server_properties", connection.ServerProperties }
            };

            return Task.FromResult(HealthCheckResult.Healthy(
                "RabbitMQ is accessible.",
                data: data));
        }
        catch (Exception ex)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy(
                "RabbitMQ is not accessible.",
                ex,
                new Dictionary<string, object>
                {
                    { "is_open", false },
                    { "error", ex.Message }
                }));
        }
    }
}
