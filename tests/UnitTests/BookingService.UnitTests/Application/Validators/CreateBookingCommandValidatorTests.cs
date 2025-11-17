using FluentAssertions;
using FluentValidation.TestHelper;
using BookingService.Application.Commands;
using BookingService.Application.Validators;
using Xunit;

namespace BookingService.UnitTests.Application.Validators;

public class CreateBookingCommandValidatorTests
{
    private readonly CreateBookingCommandValidator _validator;

    public CreateBookingCommandValidatorTests()
    {
        _validator = new CreateBookingCommandValidator();
    }

    [Fact]
    public void Validate_ValidCommand_ShouldNotHaveValidationErrors()
    {
        // Arrange
        var command = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: new List<PassengerDto>
            {
                new PassengerDto(
                    FirstName: "John",
                    LastName: "Doe",
                    DateOfBirth: new DateTime(1990, 1, 1),
                    PassengerType: "Adult",
                    DocumentNumber: "AB123456"
                )
            },
            PreferredPaymentMethod: "CreditCard"
        );

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_EmptyUserId_ShouldHaveValidationError()
    {
        // Arrange
        var command = new CreateBookingCommand(
            UserId: Guid.Empty,
            ItineraryId: Guid.NewGuid(),
            Passengers: new List<PassengerDto>
            {
                new PassengerDto("John", "Doe", new DateTime(1990, 1, 1), "Adult", "AB123456")
            },
            PreferredPaymentMethod: "CreditCard"
        );

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.UserId)
            .WithErrorMessage("*UserId*required*");
    }

    [Fact]
    public void Validate_EmptyItineraryId_ShouldHaveValidationError()
    {
        // Arrange
        var command = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.Empty,
            Passengers: new List<PassengerDto>
            {
                new PassengerDto("John", "Doe", new DateTime(1990, 1, 1), "Adult", "AB123456")
            },
            PreferredPaymentMethod: "CreditCard"
        );

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.ItineraryId)
            .WithErrorMessage("*ItineraryId*required*");
    }

    [Fact]
    public void Validate_EmptyPassengerList_ShouldHaveValidationError()
    {
        // Arrange
        var command = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: new List<PassengerDto>(),
            PreferredPaymentMethod: "CreditCard"
        );

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Passengers)
            .WithErrorMessage("*at least one passenger*");
    }

    [Fact]
    public void Validate_TooManyPassengers_ShouldHaveValidationError()
    {
        // Arrange
        var passengers = new List<PassengerDto>();
        for (int i = 0; i < 11; i++)
        {
            passengers.Add(new PassengerDto($"Passenger{i}", "Test", new DateTime(1990, 1, 1), "Adult", $"DOC{i}"));
        }

        var command = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: passengers,
            PreferredPaymentMethod: "CreditCard"
        );

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Passengers)
            .WithErrorMessage("*maximum*10*passengers*");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Validate_PassengerWithInvalidFirstName_ShouldHaveValidationError(string firstName)
    {
        // Arrange
        var command = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: new List<PassengerDto>
            {
                new PassengerDto(firstName, "Doe", new DateTime(1990, 1, 1), "Adult", "AB123456")
            },
            PreferredPaymentMethod: "CreditCard"
        );

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor("Passengers[0].FirstName");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Validate_PassengerWithInvalidLastName_ShouldHaveValidationError(string lastName)
    {
        // Arrange
        var command = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: new List<PassengerDto>
            {
                new PassengerDto("John", lastName, new DateTime(1990, 1, 1), "Adult", "AB123456")
            },
            PreferredPaymentMethod: "CreditCard"
        );

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor("Passengers[0].LastName");
    }

    [Fact]
    public void Validate_PassengerWithFutureDateOfBirth_ShouldHaveValidationError()
    {
        // Arrange
        var command = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: new List<PassengerDto>
            {
                new PassengerDto("John", "Doe", DateTime.Now.AddDays(1), "Adult", "AB123456")
            },
            PreferredPaymentMethod: "CreditCard"
        );

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor("Passengers[0].DateOfBirth")
            .WithErrorMessage("*cannot be in the future*");
    }

    [Fact]
    public void Validate_PassengerTooOld_ShouldHaveValidationError()
    {
        // Arrange
        var command = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: new List<PassengerDto>
            {
                new PassengerDto("John", "Doe", DateTime.Now.AddYears(-151), "Adult", "AB123456")
            },
            PreferredPaymentMethod: "CreditCard"
        );

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor("Passengers[0].DateOfBirth")
            .WithErrorMessage("*must be less than 150 years*");
    }

    [Theory]
    [InlineData("Adult")]
    [InlineData("Child")]
    [InlineData("Infant")]
    [InlineData("Senior")]
    [InlineData("Youth")]
    public void Validate_ValidPassengerTypes_ShouldNotHaveValidationError(string passengerType)
    {
        // Arrange
        var command = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: new List<PassengerDto>
            {
                new PassengerDto("John", "Doe", new DateTime(1990, 1, 1), passengerType, "AB123456")
            },
            PreferredPaymentMethod: "CreditCard"
        );

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveValidationErrorFor("Passengers[0].PassengerType");
    }

    [Theory]
    [InlineData("InvalidType")]
    [InlineData("")]
    [InlineData(null)]
    public void Validate_InvalidPassengerType_ShouldHaveValidationError(string passengerType)
    {
        // Arrange
        var command = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: new List<PassengerDto>
            {
                new PassengerDto("John", "Doe", new DateTime(1990, 1, 1), passengerType, "AB123456")
            },
            PreferredPaymentMethod: "CreditCard"
        );

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor("Passengers[0].PassengerType");
    }

    [Theory]
    [InlineData("CreditCard")]
    [InlineData("DebitCard")]
    [InlineData("PayPal")]
    [InlineData("ApplePay")]
    [InlineData("GooglePay")]
    public void Validate_ValidPaymentMethods_ShouldNotHaveValidationError(string paymentMethod)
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

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.PreferredPaymentMethod);
    }

    [Theory]
    [InlineData("InvalidMethod")]
    [InlineData("")]
    [InlineData(null)]
    public void Validate_InvalidPaymentMethod_ShouldHaveValidationError(string paymentMethod)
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

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.PreferredPaymentMethod);
    }

    [Fact]
    public void Validate_PassengerWithMissingDocumentNumber_ShouldHaveValidationError()
    {
        // Arrange
        var command = new CreateBookingCommand(
            UserId: Guid.NewGuid(),
            ItineraryId: Guid.NewGuid(),
            Passengers: new List<PassengerDto>
            {
                new PassengerDto("John", "Doe", new DateTime(1990, 1, 1), "Adult", null)
            },
            PreferredPaymentMethod: "CreditCard"
        );

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor("Passengers[0].DocumentNumber")
            .WithErrorMessage("*document number*required*");
    }
}
