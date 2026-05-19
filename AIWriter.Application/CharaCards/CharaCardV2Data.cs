using System.Text.Json.Serialization;

namespace AIWriter.Application.CharaCards;

public sealed class CharaCardV2Data
{
    public string? Name { get; init; } = string.Empty;

    public string? Description { get; init; } = string.Empty;

    public string? Personality { get; init; } = string.Empty;

    [JsonPropertyName("first_mes")]
    public string? FirstMessage { get; init; } = string.Empty;

    public string? Avatar { get; init; } = string.Empty;

    [JsonPropertyName("mes_example")]
    public string? MessageExample { get; init; } = string.Empty;

    public string? Scenario { get; init; } = string.Empty;

    [JsonPropertyName("creator_notes")]
    public string? CreatorNotes { get; init; } = string.Empty;

    [JsonPropertyName("system_prompt")]
    public string? SystemPrompt { get; init; } = string.Empty;

    [JsonPropertyName("post_history_instructions")]
    public string? PostHistoryInstructions { get; init; } = string.Empty;

    [JsonPropertyName("alternate_greetings")]
    public IReadOnlyList<string?>? AlternateGreetings { get; init; } = [];

    public IReadOnlyList<string?>? Tags { get; init; } = [];

    public string? Creator { get; init; } = string.Empty;

    [JsonPropertyName("character_version")]
    public string? CharacterVersion { get; init; } = string.Empty;

    public Dictionary<string, object?>? Extensions { get; init; } = [];

    [JsonPropertyName("character_book")]
    public CharaCardV2CharacterBook? CharacterBook { get; init; } = new();
}