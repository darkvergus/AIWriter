namespace AIWriter.Domain.Bots;

public sealed class BotProfile
{
    public CharacterSheet CharacterSheet { get; init; } = new();

    public Lorebook Lorebook { get; init; } = new();

    public Scenario Scenario { get; init; } = new();

    public InitialMessage InitialMessage { get; init; } = new();

    public IReadOnlyList<string> AlternateGreetings { get; init; } = [];

    public IReadOnlyList<string> Tags { get; init; } = [];
}