using AIWriter.Application.BotPreparation;
using AIWriter.Application.Validation;
using AIWriter.Domain.Bots;
using FluentValidation;
using Shouldly;
using Xunit;

namespace AIWriter.Tests;

public sealed class BotPreparationServiceTests
{
    [Fact]
    public async Task PrepareAsyncReturnsPreparedBotForValidProfile()
    {
        IValidator<CharacterSheet> characterSheetValidator = new CharacterSheetValidator();
        IValidator<LorebookEntry> lorebookEntryValidator = new LorebookEntryValidator();
        IValidator<Lorebook> lorebookValidator = new LorebookValidator(lorebookEntryValidator);
        IValidator<Scenario> scenarioValidator = new ScenarioValidator();
        IValidator<InitialMessage> initialMessageValidator = new InitialMessageValidator();
        IValidator<BotProfile> botProfileValidator = new BotProfileValidator(characterSheetValidator, lorebookValidator, scenarioValidator, initialMessageValidator);
        BotPreparationService service = new(botProfileValidator, TimeProvider.System);
        BotProfile botProfile = TestData.CreateValidBotProfile();

        PrepareBotResult prepareBotResult = await service.PrepareAsync(botProfile);

        prepareBotResult.IsValid.ShouldBeTrue();
        prepareBotResult.PreparedBot.ShouldNotBeNull();
        prepareBotResult.Issues.ShouldBeEmpty();
    }
}
