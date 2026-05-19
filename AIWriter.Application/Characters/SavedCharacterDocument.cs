using AIWriter.Domain.Bots;

namespace AIWriter.Application.Characters;

public sealed class SavedCharacterDocument
{
    public SavedCharacterSummary Summary { get; init; } = new();

    public BotProfile BotProfile { get; init; } = new();

    public string Format { get; init; } = "aiwriter_draft";

    public int FormatVersion { get; init; } = 1;

    public DateTimeOffset SavedAt { get; init; }
}