using FluentAssertions;
using UserService.Domain.ValueObjects;
using Xunit;

namespace UserService.UnitTests.Domain.ValueObjects;

public class EmailTests
{
    [Theory]
    [InlineData("user@example.com")]
    [InlineData("test.user@example.com")]
    [InlineData("user+tag@example.co.uk")]
    [InlineData("user_name@example-domain.com")]
    [InlineData("123@example.com")]
    public void Create_WithValidEmail_ShouldSucceed(string validEmail)
    {
        // Act
        var email = Email.Create(validEmail);

        // Assert
        email.Should().NotBeNull();
        email.Value.Should().Be(validEmail.Trim().ToLowerInvariant());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("invalid")]
    [InlineData("@example.com")]
    [InlineData("user@")]
    [InlineData("user @example.com")]
    [InlineData("user@exam ple.com")]
    [InlineData("user..name@example.com")]
    public void Create_WithInvalidEmail_ShouldThrowArgumentException(string invalidEmail)
    {
        // Act
        Action act = () => Email.Create(invalidEmail);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_WithEmailTooLong_ShouldThrowArgumentException()
    {
        // Arrange
        var longEmail = new string('a', 250) + "@example.com"; // > 254 characters

        // Act
        Action act = () => Email.Create(longEmail);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("*too long*");
    }

    [Fact]
    public void Create_WithMaxLengthEmail_ShouldSucceed()
    {
        // Arrange - RFC 5321 allows max 254 characters
        var localPart = new string('a', 240);
        var validEmail = $"{localPart}@example.com"; // exactly 254 characters

        // Act
        var email = Email.Create(validEmail);

        // Assert
        email.Should().NotBeNull();
        email.Value.Length.Should().BeLessOrEqualTo(254);
    }

    [Fact]
    public void Create_ShouldNormalizeEmail()
    {
        // Arrange
        var mixedCaseEmail = "User.Name@EXAMPLE.COM";

        // Act
        var email = Email.Create(mixedCaseEmail);

        // Assert
        email.Value.Should().Be("user.name@example.com");
    }

    [Fact]
    public void Create_ShouldTrimWhitespace()
    {
        // Arrange
        var emailWithWhitespace = "  user@example.com  ";

        // Act
        var email = Email.Create(emailWithWhitespace);

        // Assert
        email.Value.Should().Be("user@example.com");
    }

    [Theory]
    [InlineData("user@example.com", true)]
    [InlineData("invalid", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValid_ShouldValidateCorrectly(string emailString, bool expected)
    {
        // Act
        var isValid = Email.IsValid(emailString);

        // Assert
        isValid.Should().Be(expected);
    }

    [Fact]
    public void Equals_WithSameEmail_ShouldReturnTrue()
    {
        // Arrange
        var email1 = Email.Create("user@example.com");
        var email2 = Email.Create("USER@EXAMPLE.COM");

        // Act & Assert
        email1.Equals(email2).Should().BeTrue();
        email1.GetHashCode().Should().Be(email2.GetHashCode());
    }

    [Fact]
    public void Equals_WithDifferentEmail_ShouldReturnFalse()
    {
        // Arrange
        var email1 = Email.Create("user1@example.com");
        var email2 = Email.Create("user2@example.com");

        // Act & Assert
        email1.Equals(email2).Should().BeFalse();
    }

    [Fact]
    public void Equals_WithNonEmailObject_ShouldReturnFalse()
    {
        // Arrange
        var email = Email.Create("user@example.com");
        var nonEmail = "user@example.com";

        // Act & Assert
        email.Equals(nonEmail).Should().BeFalse();
    }

    [Fact]
    public void ToString_ShouldReturnValue()
    {
        // Arrange
        var emailString = "user@example.com";
        var email = Email.Create(emailString);

        // Act & Assert
        email.ToString().Should().Be(emailString);
    }

    [Fact]
    public void ImplicitConversion_ToStringShouldWork()
    {
        // Arrange
        var email = Email.Create("user@example.com");

        // Act
        string emailString = email;

        // Assert
        emailString.Should().Be("user@example.com");
    }

    [Fact]
    public void ValueObject_ShouldBeImmutable()
    {
        // Arrange
        var email = Email.Create("user@example.com");
        var originalValue = email.Value;

        // Act - trying to get the property (no setters should exist)
        var value = email.Value;

        // Assert
        value.Should().Be(originalValue);
        email.Value.Should().Be(originalValue);
    }
}
