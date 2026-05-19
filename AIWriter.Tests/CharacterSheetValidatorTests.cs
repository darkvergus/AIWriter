using AIWriter.Application.Validation;
using AIWriter.Domain.Bots;
using FluentValidation.Results;
using Shouldly;
using Xunit;

namespace AIWriter.Tests;

public sealed class CharacterSheetValidatorTests
{
    [Fact]
    public void ValidateRejectsMissingRequiredFields()
    {
        CharacterSheetValidator validator = new();
        CharacterSheet characterSheet = new();

        ValidationResult validationResult = validator.Validate(characterSheet);

        validationResult.IsValid.ShouldBeFalse();
        validationResult.Errors.ShouldContain(validationFailure => validationFailure.PropertyName == nameof(CharacterSheet.Name));
        validationResult.Errors.ShouldContain(validationFailure => validationFailure.PropertyName == nameof(CharacterSheet.Details));
    }
}
