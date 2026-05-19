using System.Text.Json.Serialization;

namespace AIWriter.Application.CharaCards;

public sealed class CharaCardV2CharacterBook
{
    public string? Name { get; init; } = string.Empty;

    public string? Description { get; init; } = string.Empty;

    [JsonPropertyName("scan_depth")]
    public int ScanDepth { get; init; } = 50;

    [JsonPropertyName("token_budget")]
    public int TokenBudget { get; init; } = 1512;

    [JsonPropertyName("recursive_scanning")]
    public bool RecursiveScanning { get; init; }

    public Dictionary<string, object?>? Extensions { get; init; } = [];

    public IReadOnlyList<CharaCardV2CharacterBookEntry?>? Entries { get; init; } = [];
}