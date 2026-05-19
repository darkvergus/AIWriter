using AIWriter.Application.BotPreparation.Interfaces;
using AIWriter.Domain.Bots;
using AIWriter.Domain.Validation;
using FluentValidation;
using FluentValidation.Results;

namespace AIWriter.Application.BotPreparation;

public sealed class BotPreparationService(IValidator<BotProfile> botProfileValidator, TimeProvider timeProvider) : IBotPreparationService
{
    public async Task<PrepareBotResult> PrepareAsync(BotProfile botProfile, CancellationToken cancellationToken = default)
    {
        ValidationResult validationResult = await botProfileValidator.ValidateAsync(botProfile, cancellationToken);

        if (!validationResult.IsValid)
        {
            IReadOnlyList<ValidationIssue> issues = [.. validationResult.Errors
                .Select(validationFailure => new ValidationIssue
                {
                    Field = validationFailure.PropertyName,
                    Message = validationFailure.ErrorMessage
                })];

            return PrepareBotResult.Failure(issues);
        }

        PreparedBot preparedBot = new()
        {
            BotProfile = botProfile,
            PreparedAt = timeProvider.GetUtcNow()
        };

        return PrepareBotResult.Success(preparedBot);
    }
}
