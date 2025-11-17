using BookingService.Application.Commands;
using BookingService.Application.DTOs;
using BookingService.Application.Validators;
using FluentAssertions;
using FluentValidation.TestHelper;
using Xunit;

namespace BookingService.Application.Tests.Validators;

/// <summary>
/// Comprehensive tests for CreateBookingCommandValidator
/// Tests all validation rules including edge cases
/// </summary>
public class CreateBookingCommandValidatorTests
{
    private readonly CreateBookingCommandValidator _validator;

    public CreateBookingCommandValidatorTests()
    {
        _validator = new CreateBookingCommandValidator();
    }

    #region Valid Cases

    [Fact]
    public void Validate_WithValidCommand_ShouldNotHaveErrors()
    {
        // Arrange
        var command = CreateValidCommand();

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    #endregion

    #region UserId Validation

    [Fact]
    public void Validate_WithEmptyUserId_ShouldHaveError()
    {
        // Arrange
        var command = CreateValidCommand();
        command.UserId = Guid.Empty;

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.UserId)
            .WithErrorMessage("User ID is required");
    }

    #endregion

    #region RouteId Validation

    [Fact]
    public void Validate_WithEmptyRouteId_ShouldHaveError()
    {
        // Arrange
        var command = CreateValidCommand();
        command.RouteId = Guid.Empty;

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.RouteId)
            .WithErrorMessage("Route ID is required");
    }

    #endregion

    #region Origin and Destination Validation

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WithInvalidOrigin_ShouldHaveError(string origin)
    {
        // Arrange
        var command = CreateValidCommand();
        command.Origin = origin;

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Origin)
            .WithErrorMessage("Origin is required");
    }

    [Fact]
    public void Validate_WithOriginTooLong_ShouldHaveError()
    {
        // Arrange
        var command = CreateValidCommand();
        command.Origin = new string('A', 201); // 201 characters

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Origin)
            .WithErrorMessage("Origin must not exceed 200 characters");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WithInvalidDestination_ShouldHaveError(string destination)
    {
        // Arrange
        var command = CreateValidCommand();
        command.Destination = destination;

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Destination)
            .WithErrorMessage("Destination is required");
    }

    #endregion

    #region Date Validation

    [Fact]
    public void Validate_WithPastDepartureTime_ShouldHaveError()
    {
        // Arrange
        var command = CreateValidCommand();
        command.DepartureTime = DateTime.UtcNow.AddHours(-1);
        command.ArrivalTime = DateTime.UtcNow.AddHours(2);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.DepartureTime)
            .WithErrorMessage("Departure time must be in the future");
    }

    [Fact]
    public void Validate_WithArrivalBeforeDeparture_ShouldHaveError()
    {
        // Arrange
        var command = CreateValidCommand();
        command.DepartureTime = DateTime.UtcNow.AddHours(5);
        command.ArrivalTime = DateTime.UtcNow.AddHours(3);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.ArrivalTime)
            .WithErrorMessage("Arrival time must be after departure time");
    }

    [Fact]
    public void Validate_WithSameDepartureAndArrival_ShouldHaveError()
    {
        // Arrange
        var command = CreateValidCommand();
        var time = DateTime.UtcNow.AddHours(5);
        command.DepartureTime = time;
        command.ArrivalTime = time;

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.ArrivalTime);
    }

    #endregion

    #region Price and Currency Validation

    [Theory]
    [InlineData(-0.01)]
    [InlineData(-100)]
    public void Validate_WithNegativePrice_ShouldHaveError(decimal price)
    {
        // Arrange
        var command = CreateValidCommand();
        command.TotalPrice = price;

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.TotalPrice)
            .WithErrorMessage("Total price must be non-negative");
    }

    [Fact]
    public void Validate_WithZeroPrice_ShouldNotHaveError()
    {
        // Arrange - Free transport service
        var command = CreateValidCommand();
        command.TotalPrice = 0;

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.TotalPrice);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WithInvalidCurrency_ShouldHaveError(string currency)
    {
        // Arrange
        var command = CreateValidCommand();
        command.Currency = currency;

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Currency)
            .WithErrorMessage("Currency is required");
    }

    [Theory]
    [InlineData("EU")]      // Too short
    [InlineData("EURO")]    // Too long
    [InlineData("eu")]      // Not 3 letters
    public void Validate_WithInvalidCurrencyLength_ShouldHaveError(string currency)
    {
        // Arrange
        var command = CreateValidCommand();
        command.Currency = currency;

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Currency)
            .WithErrorMessage("Currency must be a 3-letter code (e.g., EUR, USD)");
    }

    [Theory]
    [InlineData("EUR")]
    [InlineData("USD")]
    [InlineData("GBP")]
    public void Validate_WithValidCurrency_ShouldNotHaveError(string currency)
    {
        // Arrange
        var command = CreateValidCommand();
        command.Currency = currency;

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.Currency);
    }

    #endregion

    #region Passengers Validation

    [Fact]
    public void Validate_WithNoPassengers_ShouldHaveError()
    {
        // Arrange
        var command = CreateValidCommand();
        command.Passengers = new List<CreatePassengerDto>();

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Passengers)
            .WithErrorMessage("At least one passenger is required");
    }

    [Fact]
    public void Validate_WithTooManyPassengers_ShouldHaveError()
    {
        // Arrange
        var command = CreateValidCommand();
        command.Passengers = Enumerable.Range(1, 10) // 10 passengers
            .Select(_ => CreateValidPassenger())
            .ToList();

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Passengers)
            .WithErrorMessage("Maximum 9 passengers per booking");
    }

    [Fact]
    public void Validate_WithNinePassengers_ShouldNotHaveError()
    {
        // Arrange
        var command = CreateValidCommand();
        command.Passengers = Enumerable.Range(1, 9) // 9 passengers (max allowed)
            .Select(_ => CreateValidPassenger())
            .ToList();

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.Passengers);
    }

    [Fact]
    public void Validate_WithInvalidPassengerEmail_ShouldHaveError()
    {
        // Arrange
        var command = CreateValidCommand();
        command.Passengers[0].Email = "invalid-email";

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor("Passengers[0].Email")
            .WithErrorMessage("Invalid email format");
    }

    [Fact]
    public void Validate_WithFutureDateOfBirth_ShouldHaveError()
    {
        // Arrange
        var command = CreateValidCommand();
        command.Passengers[0].DateOfBirth = DateTime.Today.AddDays(1);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor("Passengers[0].DateOfBirth")
            .WithErrorMessage("Date of birth cannot be in the future");
    }

    #endregion

    #region RouteDetailsJson Validation

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WithInvalidRouteDetails_ShouldHaveError(string routeDetails)
    {
        // Arrange
        var command = CreateValidCommand();
        command.RouteDetailsJson = routeDetails;

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.RouteDetailsJson)
            .WithErrorMessage("Route details are required");
    }

    #endregion

    #region Helper Methods

    private CreateBookingCommand CreateValidCommand()
    {
        return new CreateBookingCommand
        {
            UserId = Guid.NewGuid(),
            RouteId = Guid.NewGuid(),
            Origin = "Paris Gare de Lyon",
            Destination = "Lyon Part-Dieu",
            DepartureTime = DateTime.UtcNow.AddHours(2),
            ArrivalTime = DateTime.UtcNow.AddHours(5),
            TotalPrice = 45.50m,
            Currency = "EUR",
            RouteDetailsJson = "{\"segments\":[{\"mode\":\"train\",\"duration\":180}]}",
            Passengers = new List<CreatePassengerDto>
            {
                CreateValidPassenger()
            }
        };
    }

    private CreatePassengerDto CreateValidPassenger()
    {
        return new CreatePassengerDto
        {
            FirstName = "Jean",
            LastName = "Dupont",
            Email = "jean.dupont@example.com",
            DateOfBirth = new DateTime(1990, 5, 15)
        };
    }

    #endregion
}
