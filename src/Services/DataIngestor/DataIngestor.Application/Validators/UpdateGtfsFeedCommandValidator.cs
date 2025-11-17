using DataIngestor.Application.Commands;
using FluentValidation;

namespace DataIngestor.Application.Validators;

/// <summary>
/// Validator for UpdateGtfsFeedCommand
/// </summary>
public sealed class UpdateGtfsFeedCommandValidator : AbstractValidator<UpdateGtfsFeedCommand>
{
    public UpdateGtfsFeedCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Feed ID is required");

        RuleFor(x => x.Name)
            .MaximumLength(200).WithMessage("Feed name must not exceed 200 characters")
            .When(x => !string.IsNullOrEmpty(x.Name));

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters")
            .When(x => !string.IsNullOrEmpty(x.Description));

        RuleFor(x => x.FeedUrl)
            .Must(BeAValidUrl).WithMessage("Feed URL must be a valid absolute URL")
            .When(x => !string.IsNullOrEmpty(x.FeedUrl));

        RuleFor(x => x.CountryCode)
            .Length(2).WithMessage("Country code must be 2 characters (ISO 3166-1 alpha-2)")
            .When(x => !string.IsNullOrEmpty(x.CountryCode));

        RuleFor(x => x.Region)
            .MaximumLength(100).WithMessage("Region must not exceed 100 characters")
            .When(x => !string.IsNullOrEmpty(x.Region));
    }

    private static bool BeAValidUrl(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uriResult)
            && (uriResult.Scheme == Uri.UriSchemeHttp || uriResult.Scheme == Uri.UriSchemeHttps);
    }
}
