using DataIngestor.Application.Commands;
using FluentValidation;

namespace DataIngestor.Application.Validators;

/// <summary>
/// Validator for ImportGtfsFeedCommand
/// </summary>
public sealed class ImportGtfsFeedCommandValidator : AbstractValidator<ImportGtfsFeedCommand>
{
    public ImportGtfsFeedCommandValidator()
    {
        RuleFor(x => x.FeedId)
            .NotEmpty().WithMessage("Feed ID is required");
    }
}
