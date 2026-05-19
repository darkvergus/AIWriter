using AIWriter.Domain.Bots;
using FluentValidation;

namespace AIWriter.Application.Validation;

public sealed class BotProfileValidator : AbstractValidator<BotProfile>
{
    public BotProfileValidator(IValidator<CharacterSheet> characterSheetValidator, IValidator<Lorebook> lorebookValidator, IValidator<Scenario> scenarioValidator, IValidator<InitialMessage> initialMessageValidator)
    {
        RuleFor(botProfile => botProfile.CharacterSheet).NotNull().SetValidator(characterSheetValidator);
        RuleFor(botProfile => botProfile.Lorebook).NotNull().SetValidator(lorebookValidator);
        RuleFor(botProfile => botProfile.Scenario).NotNull().SetValidator(scenarioValidator);
        RuleFor(botProfile => botProfile.InitialMessage).NotNull().SetValidator(initialMessageValidator);
    }
}
