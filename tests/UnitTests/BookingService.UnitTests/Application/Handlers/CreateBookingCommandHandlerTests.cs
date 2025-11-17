using Bogus;
using FluentAssertions;
using Moq;
using BookingService.Application.Commands;
using BookingService.Application.Handlers;
using BookingService.Domain.Entities;
using BookingService.Domain.Repositories;
using BookingService.Domain.Events;
using BookingService.Application.Services;
using Xunit;

namespace BookingService.UnitTests.Application.Handlers;

public class CreateBookingCommandHandlerTests
{
    private readonly Mock<IBookingRepository> _bookingRepositoryMock;
    private readonly Mock<IEventBus> _eventBusMock;
    private readonly Mock<IPricingService> _pricingServiceMock;
    private readonly CreateBookingCommandHandler _handler;
    private readonly Faker _faker;

    public CreateBookingCommandHandlerTests()
    {
        _bookingRepositoryMock = new Mock<IBookingRepository>();
        _eventBusMock = new Mock<IEventBus>();
        _pricingServiceMock = new Mock<IPricingService>();
        _handler = new CreateBookingCommandHandler(
            _bookingRepositoryMock.Object,
            _eventBusMock.Object,
            _pricingServiceMock.Object);
        _faker = new Faker();
    }

    [Fact]
    public async Task Handle_ValidCommand_ShouldCreateBooking()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var itineraryId = Guid.NewGuid();
        var passengers = new List<PassengerDto>
        {
            new PassengerDto(
                FirstName: "John",
                LastName: "Doe",
                DateOfBirth: new DateTime(1990, 1, 1),
                PassengerType: "Adult",
                DocumentNumber: "AB123456"
            )
        };

        var command = new CreateBookingCommand(
            UserId: userId,
            ItineraryId: itineraryId,
            Passengers: passengers,
            PreferredPaymentMethod: "CreditCard"
        );

        var expectedPrice = 50.00m;
        _pricingServiceMock
            .Setup(x => x.CalculatePriceAsync(It.IsAny<Guid>(), It.IsAny<List<PassengerDto>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedPrice);

        var savedBooking = new Booking
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ItineraryId = itineraryId,
            Status = BookingStatus.Pending,
            TotalPrice = expectedPrice,
            CreatedAt = DateTime.UtcNow
        };

        _bookingRepositoryMock
            .Setup(x => x.AddAsync(It.IsAny<Booking>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(savedBooking);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(savedBooking.Id);
        result.UserId.Should().Be(userId);
        result.ItineraryId.Should().Be(itineraryId);
        result.Status.Should().Be("Pending");
        result.TotalPrice.Should().Be(expectedPrice);

        _bookingRepositoryMock.Verify(
            x => x.AddAsync(It.Is<Booking>(b =>
                b.UserId == userId &&
                b.ItineraryId == itineraryId &&
                b.TotalPrice == expectedPrice),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_ValidCommand_ShouldPublishBookingCreatedEvent()
    {
        // Arrange
        var command = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: new List<PassengerDto>
            {
                new PassengerDto("John", "Doe", new DateTime(1990, 1, 1), "Adult", "AB123456")
            },
            PreferredPaymentMethod: "CreditCard"
        );

        _pricingServiceMock
            .Setup(x => x.CalculatePriceAsync(It.IsAny<Guid>(), It.IsAny<List<PassengerDto>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(50.00m);

        var savedBooking = new Booking
        {
            Id = Guid.NewGuid(),
            UserId = command.UserId,
            ItineraryId = command.ItineraryId,
            Status = BookingStatus.Pending,
            TotalPrice = 50.00m,
            CreatedAt = DateTime.UtcNow
        };

        _bookingRepositoryMock
            .Setup(x => x.AddAsync(It.IsAny<Booking>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(savedBooking);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _eventBusMock.Verify(
            x => x.PublishAsync(It.Is<BookingCreatedEvent>(e =>
                e.BookingId == savedBooking.Id &&
                e.UserId == command.UserId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_InvalidPassengerCount_ShouldThrowValidationException()
    {
        // Arrange
        var command = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: new List<PassengerDto>(), // Empty passenger list
            PreferredPaymentMethod: "CreditCard"
        );

        // Act
        Func<Task> act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ValidationException>()
            .WithMessage("*at least one passenger*");
    }

    [Fact]
    public async Task Handle_TooManyPassengers_ShouldThrowValidationException()
    {
        // Arrange
        var passengers = new List<PassengerDto>();
        for (int i = 0; i < 11; i++) // More than max allowed (10)
        {
            passengers.Add(new PassengerDto(
                FirstName: $"Passenger{i}",
                LastName: "Test",
                DateOfBirth: new DateTime(1990, 1, 1),
                PassengerType: "Adult",
                DocumentNumber: $"DOC{i}"
            ));
        }

        var command = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: passengers,
            PreferredPaymentMethod: "CreditCard"
        );

        // Act
        Func<Task> act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ValidationException>()
            .WithMessage("*maximum*10*passengers*");
    }

    [Fact]
    public async Task Handle_ItineraryNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        var command = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: new List<PassengerDto>
            {
                new PassengerDto("John", "Doe", new DateTime(1990, 1, 1), "Adult", "AB123456")
            },
            PreferredPaymentMethod: "CreditCard"
        );

        _pricingServiceMock
            .Setup(x => x.CalculatePriceAsync(It.IsAny<Guid>(), It.IsAny<List<PassengerDto>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException("Itinerary not found"));

        // Act
        Func<Task> act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*not found*");
    }

    [Fact]
    public async Task Handle_DatabaseError_ShouldNotPublishEvent()
    {
        // Arrange
        var command = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: new List<PassengerDto>
            {
                new PassengerDto("John", "Doe", new DateTime(1990, 1, 1), "Adult", "AB123456")
            },
            PreferredPaymentMethod: "CreditCard"
        );

        _pricingServiceMock
            .Setup(x => x.CalculatePriceAsync(It.IsAny<Guid>(), It.IsAny<List<PassengerDto>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(50.00m);

        _bookingRepositoryMock
            .Setup(x => x.AddAsync(It.IsAny<Booking>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        Func<Task> act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<Exception>();
        _eventBusMock.Verify(
            x => x.PublishAsync(It.IsAny<BookingCreatedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData("CreditCard")]
    [InlineData("DebitCard")]
    [InlineData("PayPal")]
    [InlineData("ApplePay")]
    [InlineData("GooglePay")]
    public async Task Handle_WithDifferentPaymentMethods_ShouldSucceed(string paymentMethod)
    {
        // Arrange
        var command = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: new List<PassengerDto>
            {
                new PassengerDto("John", "Doe", new DateTime(1990, 1, 1), "Adult", "AB123456")
            },
            PreferredPaymentMethod: paymentMethod
        );

        _pricingServiceMock
            .Setup(x => x.CalculatePriceAsync(It.IsAny<Guid>(), It.IsAny<List<PassengerDto>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(50.00m);

        var savedBooking = new Booking
        {
            Id = Guid.NewGuid(),
            UserId = command.UserId,
            ItineraryId = command.ItineraryId,
            Status = BookingStatus.Pending,
            TotalPrice = 50.00m,
            PreferredPaymentMethod = paymentMethod,
            CreatedAt = DateTime.UtcNow
        };

        _bookingRepositoryMock
            .Setup(x => x.AddAsync(It.IsAny<Booking>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(savedBooking);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.PreferredPaymentMethod.Should().Be(paymentMethod);
    }

    [Fact]
    public async Task Handle_WithMultiplePassengerTypes_ShouldCalculateCorrectPrice()
    {
        // Arrange
        var passengers = new List<PassengerDto>
        {
            new PassengerDto("Adult1", "Test", new DateTime(1980, 1, 1), "Adult", "AD1"),
            new PassengerDto("Child1", "Test", new DateTime(2015, 1, 1), "Child", "CH1"),
            new PassengerDto("Senior1", "Test", new DateTime(1950, 1, 1), "Senior", "SE1")
        };

        var command = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: passengers,
            PreferredPaymentMethod: "CreditCard"
        );

        var expectedPrice = 120.00m; // Different pricing for different passenger types
        _pricingServiceMock
            .Setup(x => x.CalculatePriceAsync(command.ItineraryId, passengers, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedPrice);

        var savedBooking = new Booking
        {
            Id = Guid.NewGuid(),
            UserId = command.UserId,
            ItineraryId = command.ItineraryId,
            Status = BookingStatus.Pending,
            TotalPrice = expectedPrice,
            CreatedAt = DateTime.UtcNow
        };

        _bookingRepositoryMock
            .Setup(x => x.AddAsync(It.IsAny<Booking>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(savedBooking);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.TotalPrice.Should().Be(expectedPrice);
        _pricingServiceMock.Verify(
            x => x.CalculatePriceAsync(command.ItineraryId, passengers, It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
