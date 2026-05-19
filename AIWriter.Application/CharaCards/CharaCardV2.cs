using System.Text.Json.Serialization;

namespace AIWriter.Application.CharaCards;

public sealed class CharaCardV2
{
    public string? Spec { get; init; } = "chara_card_v2";

    [JsonPropertyName("spec_version")]
    public string? SpecVersion { get; init; } = "2.0";

    public CharaCardV2Data? Data { get; init; } = new();
}