using DataIngestor.Domain.Services;
using DataIngestor.Infrastructure.Clients;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Moq.Protected;
using System.Net;
using System.Text.Json;
using Xunit;

namespace DataImport.UnitTests.Clients;

public class TransportDataGouvClientTests
{
    private readonly Mock<IHttpClientFactory> _httpClientFactoryMock;
    private readonly Mock<ILogger<TransportDataGouvClient>> _loggerMock;
    private readonly TransportDataGouvOptions _options;

    public TransportDataGouvClientTests()
    {
        _httpClientFactoryMock = new Mock<IHttpClientFactory>();
        _loggerMock = new Mock<ILogger<TransportDataGouvClient>>();
        _options = new TransportDataGouvOptions
        {
            TimeoutSeconds = 300,
            RateLimitDelayMs = 100
        };
    }

    [Fact]
    public async Task GetDatasetsAsync_ReturnsDatasets_WhenApiReturnsValidResponse()
    {
        // Arrange
        var responseJson = JsonSerializer.Serialize(new
        {
            data = new[]
            {
                new
                {
                    id = "dataset-1",
                    title = "GTFS Feed 1",
                    description = "Test dataset",
                    regions = new[] { "Île-de-France" },
                    types = new[] { "public-transit" },
                    resources = new[]
                    {
                        new
                        {
                            id = "resource-1",
                            url = "https://example.com/gtfs.zip",
                            format = "GTFS",
                            title = "GTFS Data"
                        }
                    }
                }
            },
            meta = new
            {
                total = 1
            }
        });

        var handlerMock = new Mock<HttpMessageHandler>();
        handlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(responseJson)
            });

        var httpClient = new HttpClient(handlerMock.Object);
        _httpClientFactoryMock.Setup(_ => _.CreateClient(It.IsAny<string>())).Returns(httpClient);

        var client = new TransportDataGouvClient(
            _httpClientFactoryMock.Object,
            _loggerMock.Object,
            Options.Create(_options));

        // Act
        var result = await client.GetDatasetsAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Single(result.Datasets);
        Assert.Equal("dataset-1", result.Datasets[0].Id);
        Assert.Equal("GTFS Feed 1", result.Datasets[0].Title);
        Assert.Equal(1, result.TotalCount);
    }

    [Fact]
    public async Task CheckHealthAsync_ReturnsHealthy_WhenApiIsAccessible()
    {
        // Arrange
        var handlerMock = new Mock<HttpMessageHandler>();
        handlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent("{}")
            });

        var httpClient = new HttpClient(handlerMock.Object);
        _httpClientFactoryMock.Setup(_ => _.CreateClient(It.IsAny<string>())).Returns(httpClient);

        var client = new TransportDataGouvClient(
            _httpClientFactoryMock.Object,
            _loggerMock.Object,
            Options.Create(_options));

        // Act
        var result = await client.CheckHealthAsync();

        // Assert
        Assert.True(result.IsHealthy);
        Assert.NotNull(result.Message);
        Assert.NotNull(result.ResponseTime);
    }

    [Fact]
    public async Task GetDatasetByIdAsync_ReturnsNull_WhenDatasetNotFound()
    {
        // Arrange
        var handlerMock = new Mock<HttpMessageHandler>();
        handlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.NotFound
            });

        var httpClient = new HttpClient(handlerMock.Object);
        _httpClientFactoryMock.Setup(_ => _.CreateClient(It.IsAny<string>())).Returns(httpClient);

        var client = new TransportDataGouvClient(
            _httpClientFactoryMock.Object,
            _loggerMock.Object,
            Options.Create(_options));

        // Act
        var result = await client.GetDatasetByIdAsync("non-existent-id");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task DiscoverAllFeedsAsync_ReturnsFeeds_WhenDatasetsAvailable()
    {
        // Arrange
        var responseJson = JsonSerializer.Serialize(new
        {
            data = new[]
            {
                new
                {
                    id = "dataset-1",
                    title = "GTFS Feed Paris",
                    regions = new[] { "Île-de-France" },
                    types = new[] { "gtfs" },
                    resources = new[]
                    {
                        new
                        {
                            id = "resource-1",
                            url = "https://example.com/paris.gtfs.zip",
                            format = "GTFS"
                        }
                    }
                }
            },
            meta = new { total = 1 }
        });

        var handlerMock = new Mock<HttpMessageHandler>();
        handlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(responseJson)
            });

        var httpClient = new HttpClient(handlerMock.Object);
        _httpClientFactoryMock.Setup(_ => _.CreateClient(It.IsAny<string>())).Returns(httpClient);

        var client = new TransportDataGouvClient(
            _httpClientFactoryMock.Object,
            _loggerMock.Object,
            Options.Create(_options));

        // Act
        var result = await client.DiscoverAllFeedsAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Single(result);
        Assert.Equal("dataset-1", result[0].ExternalId);
        Assert.Equal("GTFS Feed Paris", result[0].Name);
        Assert.Equal("FR", result[0].CountryCode);
    }
}
