using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Moq.Protected;
using RealtimeService.Domain.Services;
using RealtimeService.Infrastructure.Clients;
using StackExchange.Redis;
using System.Net;
using System.Text.Json;
using Xunit;

namespace RealtimeService.UnitTests.Clients;

public class GbfsClientTests
{
    private readonly Mock<IHttpClientFactory> _httpClientFactoryMock;
    private readonly Mock<ILogger<GbfsClient>> _loggerMock;
    private readonly GbfsOptions _options;

    public GbfsClientTests()
    {
        _httpClientFactoryMock = new Mock<IHttpClientFactory>();
        _loggerMock = new Mock<ILogger<GbfsClient>>();
        _options = new GbfsOptions
        {
            EnableCaching = false // Disable for unit tests
        };
    }

    [Fact]
    public async Task InitializeAsync_SuccessfullyParsesDiscoveryFile()
    {
        // Arrange
        var discoveryJson = JsonSerializer.Serialize(new
        {
            data = new
            {
                language = "fr",
                feeds = new[]
                {
                    new
                    {
                        name = "system_information",
                        url = "https://example.com/system_information.json"
                    },
                    new
                    {
                        name = "station_information",
                        url = "https://example.com/station_information.json"
                    }
                }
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
                Content = new StringContent(discoveryJson)
            });

        var httpClient = new HttpClient(handlerMock.Object);
        _httpClientFactoryMock.Setup(_ => _.CreateClient(It.IsAny<string>())).Returns(httpClient);

        var client = new GbfsClient(
            _httpClientFactoryMock.Object,
            _loggerMock.Object,
            Options.Create(_options));

        // Act
        await client.InitializeAsync("https://example.com/gbfs.json");

        // Assert - no exception means successful initialization
        // Further validation would require accessing private fields or exposing more state
    }

    [Fact]
    public async Task GetSystemInformationAsync_ReturnsValidSystemInfo()
    {
        // Arrange
        var discoveryJson = JsonSerializer.Serialize(new
        {
            data = new
            {
                language = "fr",
                feeds = new[]
                {
                    new
                    {
                        name = "system_information",
                        url = "https://example.com/system_information.json"
                    }
                }
            }
        });

        var systemInfoJson = JsonSerializer.Serialize(new
        {
            data = new
            {
                system_id = "velib_paris",
                name = "Vélib' Métropole",
                short_name = "Vélib'",
                language = "fr",
                timezone = "Europe/Paris",
                phone_number = "+33123456789",
                email = "contact@velib.fr"
            }
        });

        var handlerMock = new Mock<HttpMessageHandler>();
        var callCount = 0;
        handlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(() =>
            {
                callCount++;
                var content = callCount == 1 ? discoveryJson : systemInfoJson;
                return new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent(content)
                };
            });

        var httpClient = new HttpClient(handlerMock.Object);
        _httpClientFactoryMock.Setup(_ => _.CreateClient(It.IsAny<string>())).Returns(httpClient);

        var client = new GbfsClient(
            _httpClientFactoryMock.Object,
            _loggerMock.Object,
            Options.Create(_options));

        await client.InitializeAsync("https://example.com/gbfs.json");

        // Act
        var result = await client.GetSystemInformationAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Equal("velib_paris", result.SystemId);
        Assert.Equal("Vélib' Métropole", result.Name);
        Assert.Equal("Vélib'", result.ShortName);
        Assert.Equal("fr", result.Language);
        Assert.Equal("Europe/Paris", result.Timezone);
    }

    [Fact]
    public async Task GetStationsAsync_ReturnsStationList()
    {
        // Arrange
        var discoveryJson = JsonSerializer.Serialize(new
        {
            data = new
            {
                language = "fr",
                feeds = new[]
                {
                    new
                    {
                        name = "station_information",
                        url = "https://example.com/station_information.json"
                    }
                }
            }
        });

        var stationsJson = JsonSerializer.Serialize(new
        {
            data = new
            {
                stations = new[]
                {
                    new
                    {
                        station_id = "station_1",
                        name = "République",
                        lat = 48.8675,
                        lon = 2.3644,
                        address = "Place de la République",
                        capacity = 30,
                        rental_methods = new[] { "CREDITCARD", "KEY" }
                    }
                }
            }
        });

        var handlerMock = new Mock<HttpMessageHandler>();
        var callCount = 0;
        handlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(() =>
            {
                callCount++;
                var content = callCount == 1 ? discoveryJson : stationsJson;
                return new HttpResponseMessage
                {
                    StatusCode = HttpStatusCode.OK,
                    Content = new StringContent(content)
                };
            });

        var httpClient = new HttpClient(handlerMock.Object);
        _httpClientFactoryMock.Setup(_ => _.CreateClient(It.IsAny<string>())).Returns(httpClient);

        var client = new GbfsClient(
            _httpClientFactoryMock.Object,
            _loggerMock.Object,
            Options.Create(_options));

        await client.InitializeAsync("https://example.com/gbfs.json");

        // Act
        var result = await client.GetStationsAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Single(result);

        var station = result[0];
        Assert.Equal("station_1", station.StationId);
        Assert.Equal("République", station.Name);
        Assert.Equal(48.8675, station.Latitude);
        Assert.Equal(2.3644, station.Longitude);
        Assert.Equal(30, station.Capacity);
        Assert.Equal(2, station.RentalMethods.Count);
    }

    [Fact]
    public async Task CheckHealthAsync_ReturnsTrue_WhenApiIsAccessible()
    {
        // Arrange
        var discoveryJson = JsonSerializer.Serialize(new
        {
            data = new
            {
                language = "fr",
                feeds = new[]
                {
                    new
                    {
                        name = "system_information",
                        url = "https://example.com/system_information.json"
                    }
                }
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
                Content = new StringContent(discoveryJson)
            });

        var httpClient = new HttpClient(handlerMock.Object);
        _httpClientFactoryMock.Setup(_ => _.CreateClient(It.IsAny<string>())).Returns(httpClient);

        var client = new GbfsClient(
            _httpClientFactoryMock.Object,
            _loggerMock.Object,
            Options.Create(_options));

        await client.InitializeAsync("https://example.com/gbfs.json");

        // Act
        var result = await client.CheckHealthAsync();

        // Assert
        Assert.True(result);
    }
}
