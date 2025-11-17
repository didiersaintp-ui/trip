using FluentAssertions;
using UserService.Domain.ValueObjects;
using Xunit;

namespace UserService.UnitTests.Domain.ValueObjects;

public class PasswordTests
{
    [Theory]
    [InlineData("Password123!")]
    [InlineData("MyP@ssw0rd")]
    [InlineData("C0mpl3x!Pass")]
    [InlineData("Abcdef1!")]
    public void Create_WithValidPassword_ShouldSucceed(string validPassword)
    {
        // Act
        var password = Password.Create(validPassword);

        // Assert
        password.Should().NotBeNull();
        password.Hash.Should().NotBeNullOrEmpty();
        password.Hash.Should().NotBe(validPassword); // Should be hashed
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("short")] // Too short
    [InlineData("nouppercase123!")] // No uppercase
    [InlineData("NOLOWERCASE123!")] // No lowercase
    [InlineData("NoDigits!!")] // No digits
    [InlineData("NoSpecial123")] // No special characters
    public void Create_WithInvalidPassword_ShouldThrowArgumentException(string invalidPassword)
    {
        // Act
        Action act = () => Password.Create(invalidPassword);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_WithPasswordTooLong_ShouldThrowArgumentException()
    {
        // Arrange
        var longPassword = "P@ssw0rd" + new string('a', 130); // > 128 characters

        // Act
        Action act = () => Password.Create(longPassword);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*too long*");
    }

    [Fact]
    public void Verify_WithCorrectPassword_ShouldReturnTrue()
    {
        // Arrange
        var plainPassword = "Password123!";
        var password = Password.Create(plainPassword);

        // Act
        var result = password.Verify(plainPassword);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void Verify_WithIncorrectPassword_ShouldReturnFalse()
    {
        // Arrange
        var plainPassword = "Password123!";
        var password = Password.Create(plainPassword);

        // Act
        var result = password.Verify("WrongPassword123!");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Create_SamePlainPassword_ShouldProduceDifferentHashes()
    {
        // Arrange
        var plainPassword = "Password123!";

        // Act
        var password1 = Password.Create(plainPassword);
        var password2 = Password.Create(plainPassword);

        // Assert
        password1.Hash.Should().NotBe(password2.Hash); // Due to salt
    }

    [Theory]
    [InlineData("Password123!", true)]
    [InlineData("short", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValid_ShouldValidateCorrectly(string passwordString, bool expected)
    {
        // Act
        var isValid = Password.IsValid(passwordString);

        // Assert
        isValid.Should().Be(expected);
    }

    [Fact]
    public void ValueObject_ShouldBeImmutable()
    {
        // Arrange
        var password = Password.Create("Password123!");
        var originalHash = password.Hash;

        // Act
        var hash = password.Hash;

        // Assert
        hash.Should().Be(originalHash);
        password.Hash.Should().Be(originalHash);
    }

    [Fact]
    public void Create_ShouldNotStoreRawPassword()
    {
        // Arrange
        var plainPassword = "Password123!";

        // Act
        var password = Password.Create(plainPassword);

        // Assert
        password.Hash.Should().NotContain(plainPassword);
        password.ToString().Should().NotContain(plainPassword);
    }
}
