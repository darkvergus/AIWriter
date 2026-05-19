using System.Text.Json.Serialization;

namespace AIWriter.Application.CharaCards;

public sealed class CharaCardV2CharacterBookEntry
{
    public string? Name { get; init; } = string.Empty;

    public IReadOnlyList<string?>? Keys { get; init; } = [];

    [JsonPropertyName("secondary_keys")]
    public IReadOnlyList<string?>? SecondaryKeys { get; init; } = [];

    public string? Content { get; init; } = string.Empty;

    public bool Enabled { get; init; } = true;

    [JsonPropertyName("insertion_order")]
    public int InsertionOrder { get; init; } = 100;

    [JsonPropertyName("case_sensitive")]
    public bool CaseSensitive { get; init; }

    public int Priority { get; init; } = 10;

    public int Id { get; init; }

    public string? Comment { get; init; } = string.Empty;

    public bool Selective { get; init; } = true;

    public bool Constant { get; init; }

    [JsonConverter(typeof(CharaCardV2EntryPositionConverter))]
    public string? Position { get; init; } = "before_char";

    public Dictionary<string, object?>? Extensions { get; init; } = [];

    public int Probability { get; init; } = 100;

    [JsonPropertyName("selectiveLogic")]
    public int SelectiveLogic { get; init; }
}