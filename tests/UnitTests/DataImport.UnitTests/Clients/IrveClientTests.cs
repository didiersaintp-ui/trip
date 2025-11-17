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

public class IrveClientTests
{
    private readonly Mock<IHttpClientFactory> _httpClientFactoryMock;
    private readonly Mock<ILogger<IrveClient>> _loggerMock;
    private readonly IrveOptions _options;

    public IrveClientTests()
    {
        _httpClientFactoryMock = new Mock<IHttpClientFactory>();
        _loggerMock = new Mock<ILogger<IrveClient>>();
        _options = new IrveOptions
        {
            CacheExpirationMinutes = 60
        };
    }

    [Fact]
    public async Task GetAllStationsAsync_ReturnsStations_WhenApiReturnsValidResponse()
    {
        // Arrange
        var responseJson = JsonSerializer.Serialize(new
        {
            records = new[]
            {
                new
                {
                    fields = new
                    {
                        id_station_itinerance = "FR-ABC-E001",
                        n_station = "Charging Station 1",
                        n_operateur = "Operator A",
                        coordonneesxy = new[] { 48.8566, 2.3522 },
                        ad_station = "123 Rue de Test",
                        commune = "Paris",
                        code_postal = "75001",
                        access = "Public",
                        type_prise = "Type 2",
                        puissance_nominale = "22",
                        type_courant = "AC",
                        id_pdc_itinerance = "FR-ABC-E001-1",
                        etat = "En service"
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
                Content = new StringContent(responseJson)
            });

        var httpClient = new HttpClient(handlerMock.Object);
        _httpClientFactoryMock.Setup(_ => _.CreateClient(It.IsAny<string>())).Returns(httpClient);

        var client = new IrveClient(
            _httpClientFactoryMock.Object,
            _loggerMock.Object,
            Options.Create(_options));

        // Act
        var result = await client.GetAllStationsAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Single(result);

        var station = result[0];
        Assert.Equal("FR-ABC-E001", station.Id);
        Assert.Equal("Charging Station 1", station.Name);
        Assert.Equal("Operator A", station.OperatorName);
        Assert.Equal(48.8566, station.Latitude);
        Assert.Equal(2.3522, station.Longitude);
        Assert.Equal("Paris", station.City);
        Assert.True(station.IsOperational);
        Assert.Single(station.ChargingPoints);
        Assert.Equal("Type 2", station.ChargingPoints[0].SocketType);
        Assert.Equal(22, station.ChargingPoints[0].PowerKw);
    }

    [Fact]
    public async Task SearchStationsAsync_FiltersStationsByOperator()
    {
        // Arrange
        var responseJson = JsonSerializer.Serialize(new
        {
            records = new[]
            {
                new
                {
                    fields = new
                    {
                        id_station_itinerance = "FR-ABC-E001",
                        n_station = "Station A",
                        n_operateur = "Operator A",
                        coordonneesxy = new[] { 48.8566, 2.3522 },
                        ad_station = "123 Rue",
                        commune = "Paris",
                        code_postal = "75001",
                        type_prise = "Type 2",
                        puissance_nominale = "22",
                        type_courant = "AC",
                        id_pdc_itinerance = "FR-ABC-E001-1"
                    }
                },
                new
                {
                    fields = new
                    {
                        id_station_itinerance = "FR-XYZ-E001",
                        n_station = "Station B",
                        n_operateur = "Operator B",
                        coordonneesxy = new[] { 48.8566, 2.3522 },
                        ad_station = "456 Rue",
                        commune = "Paris",
                        code_postal = "75001",
                        type_prise = "Type 2",
                        puissance_nominale = "50",
                        type_courant = "DC",
                        id_pdc_itinerance = "FR-XYZ-E001-1"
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
                Content = new StringContent(responseJson)
            });

        var httpClient = new HttpClient(handlerMock.Object);
        _httpClientFactoryMock.Setup(_ => _.CreateClient(It.IsAny<string>())).Returns(httpClient);

        var client = new IrveClient(
            _httpClientFactoryMock.Object,
            _loggerMock.Object,
            Options.Create(_options));

        var filter = new ChargingStationFilter
        {
            OperatorName = "Operator A"
        };

        // Act
        var result = await client.SearchStationsAsync(filter);

        // Assert
        Assert.NotNull(result);
        Assert.Single(result);
        Assert.Equal("Operator A", result[0].OperatorName);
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

        var client = new IrveClient(
            _httpClientFactoryMock.Object,
            _loggerMock.Object,
            Options.Create(_options));

        // Act
        var result = await client.CheckHealthAsync();

        // Assert
        Assert.True(result.IsHealthy);
        Assert.NotNull(result.Message);
    }
}
