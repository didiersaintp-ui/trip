using DataIngestor.Application.Commands;
using FluentValidation;

namespace DataIngestor.Application.Validators;

/// <summary>
/// Validator for CreateGtfsFeedCommand
/// </summary>
public sealed class CreateGtfsFeedCommandValidator : AbstractValidator<CreateGtfsFeedCommand>
{
    public CreateGtfsFeedCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Feed name is required")
            .MaximumLength(200).WithMessage("Feed name must not exceed 200 characters");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters")
            .When(x => !string.IsNullOrEmpty(x.Description));

        RuleFor(x => x.FeedUrl)
            .NotEmpty().WithMessage("Feed URL is required")
            .Must(BeAValidUrl).WithMessage("Feed URL must be a valid absolute URL");

        RuleFor(x => x.CountryCode)
            .Length(2).WithMessage("Country code must be 2 characters (ISO 3166-1 alpha-2)")
            .When(x => !string.IsNullOrEmpty(x.CountryCode));

        RuleFor(x => x.Region)
            .MaximumLength(100).WithMessage("Region must not exceed 100 characters")
            .When(x => !string.IsNullOrEmpty(x.Region));

        RuleFor(x => x.ExternalId)
            .MaximumLength(200).WithMessage("External ID must not exceed 200 characters")
            .When(x => !string.IsNullOrEmpty(x.ExternalId));
    }

    private static bool BeAValidUrl(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uriResult)
            && (uriResult.Scheme == Uri.UriSchemeHttp || uriResult.Scheme == Uri.UriSchemeHttps);
    }
}
