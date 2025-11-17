using System.Net;
using System.Net.Http.Json;
using Bogus;
using FluentAssertions;
using BookingService.Application.Commands;
using BookingService.Application.DTOs;
using BookingService.IntegrationTests.Infrastructure;
using Xunit;

namespace BookingService.IntegrationTests.Controllers;

public class BookingsControllerTests : IClassFixture<BookingServiceWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly Faker _faker;

    public BookingsControllerTests(BookingServiceWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
        _faker = new Faker();
    }

    [Fact]
    public async Task CreateBooking_WithValidRequest_ShouldReturn201Created()
    {
        // Arrange
        var command = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: new List<PassengerDto>
            {
                new PassengerDto(
                    FirstName: _faker.Name.FirstName(),
                    LastName: _faker.Name.LastName(),
                    DateOfBirth: _faker.Date.Past(30, DateTime.Now.AddYears(-18)),
                    PassengerType: "Adult",
                    DocumentNumber: _faker.Random.AlphaNumeric(8)
                )
            },
            PreferredPaymentMethod: "CreditCard"
        );

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/bookings", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var booking = await response.Content.ReadFromJsonAsync<BookingDto>();
        booking.Should().NotBeNull();
        booking!.Id.Should().NotBeEmpty();
        booking.UserId.Should().Be(command.UserId);
        booking.ItineraryId.Should().Be(command.ItineraryId);
        booking.Status.Should().Be("Pending");

        response.Headers.Location.Should().NotBeNull();
        response.Headers.Location!.ToString().Should().Contain($"/api/v1/bookings/{booking.Id}");
    }

    [Fact]
    public async Task CreateBooking_WithUnauthorized_ShouldReturn401()
    {
        // Arrange
        var client = new HttpClient { BaseAddress = _client.BaseAddress };
        // No authorization header

        var command = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: new List<PassengerDto>
            {
                new PassengerDto("John", "Doe", new DateTime(1990, 1, 1), "Adult", "AB123456")
            },
            PreferredPaymentMethod: "CreditCard"
        );

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/bookings", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateBooking_WithInvalidData_ShouldReturn400WithValidationErrors()
    {
        // Arrange
        var command = new CreateBookingCommand(
            UserId: Guid.Empty, // Invalid
            ItineraryId: Guid.Empty, // Invalid
            Passengers: new List<PassengerDto>(), // Empty list
            PreferredPaymentMethod: "InvalidMethod"
        );

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/bookings", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problemDetails = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        problemDetails.Should().NotBeNull();
        problemDetails!.Errors.Should().ContainKey("UserId");
        problemDetails.Errors.Should().ContainKey("ItineraryId");
        problemDetails.Errors.Should().ContainKey("Passengers");
        problemDetails.Errors.Should().ContainKey("PreferredPaymentMethod");
    }

    [Fact]
    public async Task GetBookingById_WithValidId_ShouldReturn200()
    {
        // Arrange
        var createCommand = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: new List<PassengerDto>
            {
                new PassengerDto("John", "Doe", new DateTime(1990, 1, 1), "Adult", "AB123456")
            },
            PreferredPaymentMethod: "CreditCard"
        );

        var createResponse = await _client.PostAsJsonAsync("/api/v1/bookings", createCommand);
        var createdBooking = await createResponse.Content.ReadFromJsonAsync<BookingDto>();

        // Act
        var response = await _client.GetAsync($"/api/v1/bookings/{createdBooking!.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var booking = await response.Content.ReadFromJsonAsync<BookingDto>();
        booking.Should().NotBeNull();
        booking!.Id.Should().Be(createdBooking.Id);
        booking.UserId.Should().Be(createdBooking.UserId);
    }

    [Fact]
    public async Task GetBookingById_WithNonExistentId_ShouldReturn404()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();

        // Act
        var response = await _client.GetAsync($"/api/v1/bookings/{nonExistentId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetBookings_WithPagination_ShouldReturnPagedResults()
    {
        // Arrange
        var userId = Guid.NewGuid();

        // Create 5 bookings
        for (int i = 0; i < 5; i++)
        {
            var command = new CreateBookingCommand(
                UserId: userId,
                ItineraryId: Guid.NewGuid(),
                Passengers: new List<PassengerDto>
                {
                    new PassengerDto($"User{i}", "Test", new DateTime(1990, 1, 1), "Adult", $"DOC{i}")
                },
                PreferredPaymentMethod: "CreditCard"
            );
            await _client.PostAsJsonAsync("/api/v1/bookings", command);
        }

        // Act
        var response = await _client.GetAsync($"/api/v1/bookings?userId={userId}&pageNumber=1&pageSize=3");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var pagedResult = await response.Content.ReadFromJsonAsync<PagedResult<BookingDto>>();
        pagedResult.Should().NotBeNull();
        pagedResult!.Items.Should().HaveCount(3);
        pagedResult.TotalCount.Should().BeGreaterOrEqualTo(5);
        pagedResult.PageNumber.Should().Be(1);
        pagedResult.PageSize.Should().Be(3);
    }

    [Fact]
    public async Task CancelBooking_WithValidId_ShouldReturn200()
    {
        // Arrange
        var createCommand = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: new List<PassengerDto>
            {
                new PassengerDto("John", "Doe", new DateTime(1990, 1, 1), "Adult", "AB123456")
            },
            PreferredPaymentMethod: "CreditCard"
        );

        var createResponse = await _client.PostAsJsonAsync("/api/v1/bookings", createCommand);
        var createdBooking = await createResponse.Content.ReadFromJsonAsync<BookingDto>();

        var cancelCommand = new CancelBookingCommand(
            BookingId: createdBooking!.Id,
            Reason: "Change of plans"
        );

        // Act
        var response = await _client.PostAsJsonAsync($"/api/v1/bookings/{createdBooking.Id}/cancel", cancelCommand);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var booking = await response.Content.ReadFromJsonAsync<BookingDto>();
        booking.Should().NotBeNull();
        booking!.Status.Should().Be("Cancelled");
    }

    [Fact]
    public async Task CancelBooking_AlreadyCancelled_ShouldReturn400()
    {
        // Arrange
        var createCommand = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: new List<PassengerDto>
            {
                new PassengerDto("John", "Doe", new DateTime(1990, 1, 1), "Adult", "AB123456")
            },
            PreferredPaymentMethod: "CreditCard"
        );

        var createResponse = await _client.PostAsJsonAsync("/api/v1/bookings", createCommand);
        var createdBooking = await createResponse.Content.ReadFromJsonAsync<BookingDto>();

        var cancelCommand = new CancelBookingCommand(createdBooking!.Id, "Reason");
        await _client.PostAsJsonAsync($"/api/v1/bookings/{createdBooking.Id}/cancel", cancelCommand);

        // Act - Try to cancel again
        var response = await _client.PostAsJsonAsync($"/api/v1/bookings/{createdBooking.Id}/cancel", cancelCommand);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ConfirmBooking_WithValidPayment_ShouldReturn200()
    {
        // Arrange
        var createCommand = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: new List<PassengerDto>
            {
                new PassengerDto("John", "Doe", new DateTime(1990, 1, 1), "Adult", "AB123456")
            },
            PreferredPaymentMethod: "CreditCard"
        );

        var createResponse = await _client.PostAsJsonAsync("/api/v1/bookings", createCommand);
        var createdBooking = await createResponse.Content.ReadFromJsonAsync<BookingDto>();

        var confirmCommand = new ConfirmBookingCommand(
            BookingId: createdBooking!.Id,
            PaymentIntentId: "pi_" + _faker.Random.AlphaNumeric(24)
        );

        // Act
        var response = await _client.PostAsJsonAsync($"/api/v1/bookings/{createdBooking.Id}/confirm", confirmCommand);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var booking = await response.Content.ReadFromJsonAsync<BookingDto>();
        booking.Should().NotBeNull();
        booking!.Status.Should().Be("Confirmed");
    }

    [Fact]
    public async Task GetTicket_WithConfirmedBooking_ShouldReturn200WithQRCode()
    {
        // Arrange
        var createCommand = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: new List<PassengerDto>
            {
                new PassengerDto("John", "Doe", new DateTime(1990, 1, 1), "Adult", "AB123456")
            },
            PreferredPaymentMethod: "CreditCard"
        );

        var createResponse = await _client.PostAsJsonAsync("/api/v1/bookings", createCommand);
        var createdBooking = await createResponse.Content.ReadFromJsonAsync<BookingDto>();

        // Confirm booking
        var confirmCommand = new ConfirmBookingCommand(createdBooking!.Id, "pi_test123");
        await _client.PostAsJsonAsync($"/api/v1/bookings/{createdBooking.Id}/confirm", confirmCommand);

        // Act
        var response = await _client.GetAsync($"/api/v1/bookings/{createdBooking.Id}/ticket");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var ticket = await response.Content.ReadFromJsonAsync<TicketDto>();
        ticket.Should().NotBeNull();
        ticket!.BookingId.Should().Be(createdBooking.Id);
        ticket.QrCode.Should().NotBeNullOrEmpty();
        ticket.TicketNumber.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task GetTicket_WithPendingBooking_ShouldReturn400()
    {
        // Arrange
        var createCommand = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: new List<PassengerDto>
            {
                new PassengerDto("John", "Doe", new DateTime(1990, 1, 1), "Adult", "AB123456")
            },
            PreferredPaymentMethod: "CreditCard"
        );

        var createResponse = await _client.PostAsJsonAsync("/api/v1/bookings", createCommand);
        var createdBooking = await createResponse.Content.ReadFromJsonAsync<BookingDto>();

        // Act
        var response = await _client.GetAsync($"/api/v1/bookings/{createdBooking!.Id}/ticket");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
