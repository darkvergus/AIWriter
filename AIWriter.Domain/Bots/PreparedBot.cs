namespace AIWriter.Domain.Bots;

public sealed class PreparedBot
{
    public BotProfile BotProfile { get; init; } = new();

    public DateTimeOffset PreparedAt { get; init; }
}
