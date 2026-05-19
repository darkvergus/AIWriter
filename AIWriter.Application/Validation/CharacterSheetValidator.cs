using AIWriter.Domain.Bots;
using FluentValidation;

namespace AIWriter.Application.Validation;

public sealed class CharacterSheetValidator : AbstractValidator<CharacterSheet>
{
    public CharacterSheetValidator()
    {
        RuleFor(characterSheet => characterSheet.Name).NotEmpty().MaximumLength(120);
        RuleFor(characterSheet => characterSheet.Details).NotEmpty().MaximumLength(12_000);
        RuleFor(characterSheet => characterSheet.DialogueExample).MaximumLength(4_000);
    }
}
