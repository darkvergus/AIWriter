using AIWriter.Application.Validation;
using AIWriter.Domain.Bots;
using FluentValidation.Results;
using Shouldly;
using Xunit;

namespace AIWriter.Tests;

public sealed class LorebookValidatorTests
{
    [Fact]
    public void ValidateRejectsDuplicateEntryTitles()
    {
        LorebookEntryValidator entryValidator = new();
        LorebookValidator validator = new(entryValidator);
        Lorebook lorebook = new()
        {
            Title = "Places",
            Entries =
            [
                new()
                {
                    Title = "Library",
                    Keywords = ["library"],
                    Description = "First description."
                },
                new()
                {
                    Title = "library",
                    Keywords = ["stacks"],
                    Description = "Second description."
                }
            ]
        };

        ValidationResult validationResult = validator.Validate(lorebook);

        validationResult.IsValid.ShouldBeFalse();
        validationResult.Errors.ShouldContain(validationFailure => validationFailure.ErrorMessage == "Lorebook entry titles must be unique.");
    }

    [Fact]
    public void ValidateAllowsCaseDifferentKeywordsInsideEntry()
    {
        LorebookEntryValidator validator = new();
        LorebookEntry lorebookEntry = new()
        {
            Title = "Library",
            Keywords = ["hell", "HELL"],
            Description = "A dangerous archive."
        };

        ValidationResult validationResult = validator.Validate(lorebookEntry);

        validationResult.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void ValidateRejectsWhitespaceNormalizedDuplicateKeywordsInsideEntry()
    {
        LorebookEntryValidator validator = new();
        LorebookEntry lorebookEntry = new()
        {
            Title = "Library",
            Keywords = ["old town", " old   town "],
            Description = "A dangerous archive."
        };

        ValidationResult validationResult = validator.Validate(lorebookEntry);

        validationResult.IsValid.ShouldBeFalse();
        validationResult.Errors.ShouldContain(validationFailure => validationFailure.ErrorMessage == "Keywords must be unique within an entry.");
    }
}
