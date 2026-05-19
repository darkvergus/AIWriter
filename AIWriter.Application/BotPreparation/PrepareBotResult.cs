using AIWriter.Domain.Bots;
using AIWriter.Domain.Validation;

namespace AIWriter.Application.BotPreparation;

public sealed class PrepareBotResult
{
    public bool IsValid { get; init; }

    public PreparedBot? PreparedBot { get; init; }

    public IReadOnlyList<ValidationIssue> Issues { get; init; } = [];

    public static PrepareBotResult Success(PreparedBot preparedBot)
    {
        PrepareBotResult result = new()
        {
            IsValid = true,
            PreparedBot = preparedBot,
            Issues = []
        };

        return result;
    }

    public static PrepareBotResult Failure(IReadOnlyList<ValidationIssue> issues)
    {
        PrepareBotResult result = new()
        {
            IsValid = false,
            PreparedBot = null,
            Issues = issues
        };

        return result;
    }
}
