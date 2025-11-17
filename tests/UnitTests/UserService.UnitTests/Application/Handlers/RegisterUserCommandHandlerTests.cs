using Bogus;
using FluentAssertions;
using Moq;
using UserService.Application.Commands;
using UserService.Application.Handlers;
using UserService.Domain.Entities;
using UserService.Domain.Services;
using Xunit;

namespace UserService.UnitTests.Application.Handlers;

public class RegisterUserCommandHandlerTests
{
    private readonly Mock<IAuthenticationService> _authenticationServiceMock;
    private readonly RegisterUserCommandHandler _handler;
    private readonly Faker _faker;

    public RegisterUserCommandHandlerTests()
    {
        _authenticationServiceMock = new Mock<IAuthenticationService>();
        _handler = new RegisterUserCommandHandler(_authenticationServiceMock.Object);
        _faker = new Faker();
    }

    [Fact]
    public async Task Handle_ValidCommand_ShouldRegisterUser()
    {
        // Arrange
        var command = new RegisterUserCommand
        (
            Email: _faker.Internet.Email(),
            Password: "Password123!",
            FirstName: _faker.Name.FirstName(),
            LastName: _faker.Name.LastName(),
            DateOfBirth: _faker.Date.Past(30, DateTime.Now.AddYears(-18)),
            PhoneNumber: _faker.Phone.PhoneNumber()
        );

        var expectedUser = new User
        {
            Id = Guid.NewGuid(),
            Email = command.Email,
            FirstName = command.FirstName,
            LastName = command.LastName,
            PhoneNumber = command.PhoneNumber,
            DateOfBirth = command.DateOfBirth,
            IsEmailConfirmed = false,
            IsPhoneConfirmed = false,
            CreatedAt = DateTime.UtcNow,
            LastLoginAt = null
        };

        _authenticationServiceMock
            .Setup(x => x.RegisterAsync(
                command.Email,
                command.Password,
                command.FirstName,
                command.LastName,
                command.DateOfBirth,
                command.PhoneNumber,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedUser);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(expectedUser.Id);
        result.Email.Should().Be(expectedUser.Email);
        result.FirstName.Should().Be(expectedUser.FirstName);
        result.LastName.Should().Be(expectedUser.LastName);
        result.PhoneNumber.Should().Be(expectedUser.PhoneNumber);
        result.DateOfBirth.Should().Be(expectedUser.DateOfBirth);
        result.IsEmailConfirmed.Should().BeFalse();
        result.IsPhoneConfirmed.Should().BeFalse();

        _authenticationServiceMock.Verify(
            x => x.RegisterAsync(
                command.Email,
                command.Password,
                command.FirstName,
                command.LastName,
                command.DateOfBirth,
                command.PhoneNumber,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_WithDuplicateEmail_ShouldThrowException()
    {
        // Arrange
        var command = new RegisterUserCommand
        (
            Email: "existing@example.com",
            Password: "Password123!",
            FirstName: "John",
            LastName: "Doe",
            DateOfBirth: new DateTime(1990, 1, 1),
            PhoneNumber: "+1234567890"
        );

        _authenticationServiceMock
            .Setup(x => x.RegisterAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Email already exists"));

        // Act
        Func<Task> act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already exists*");
    }

    [Fact]
    public async Task Handle_WithMinimumRequiredFields_ShouldSucceed()
    {
        // Arrange
        var command = new RegisterUserCommand
        (
            Email: "test@example.com",
            Password: "Password123!",
            FirstName: "John",
            LastName: "Doe",
            DateOfBirth: new DateTime(1990, 1, 1),
            PhoneNumber: null
        );

        var expectedUser = new User
        {
            Id = Guid.NewGuid(),
            Email = command.Email,
            FirstName = command.FirstName,
            LastName = command.LastName,
            DateOfBirth = command.DateOfBirth,
            PhoneNumber = null,
            IsEmailConfirmed = false,
            IsPhoneConfirmed = false,
            CreatedAt = DateTime.UtcNow
        };

        _authenticationServiceMock
            .Setup(x => x.RegisterAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedUser);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.PhoneNumber.Should().BeNull();
    }

    [Fact]
    public async Task Handle_ShouldPassCancellationToken()
    {
        // Arrange
        var command = new RegisterUserCommand
        (
            Email: "test@example.com",
            Password: "Password123!",
            FirstName: "John",
            LastName: "Doe",
            DateOfBirth: new DateTime(1990, 1, 1),
            PhoneNumber: null
        );

        var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;

        var expectedUser = new User
        {
            Id = Guid.NewGuid(),
            Email = command.Email,
            FirstName = command.FirstName,
            LastName = command.LastName,
            DateOfBirth = command.DateOfBirth,
            CreatedAt = DateTime.UtcNow
        };

        _authenticationServiceMock
            .Setup(x => x.RegisterAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<string>(),
                cancellationToken))
            .ReturnsAsync(expectedUser);

        // Act
        await _handler.Handle(command, cancellationToken);

        // Assert
        _authenticationServiceMock.Verify(
            x => x.RegisterAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<string>(),
                cancellationToken),
            Times.Once);
    }
}
