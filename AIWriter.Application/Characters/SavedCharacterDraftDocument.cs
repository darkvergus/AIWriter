using AIWriter.Domain.Bots;

namespace AIWriter.Application.Characters;

public sealed class SavedCharacterDraftDocument
{
    public string Format { get; init; } = "aiwriter_draft";

    public int FormatVersion { get; init; } = 1;

    public DateTimeOffset SavedAt { get; init; }

    public BotProfile BotProfile { get; init; } = new();
}