namespace AIWriter.Domain.Bots;

public sealed class Lorebook
{
    public string Title { get; init; } = string.Empty;

    public IReadOnlyList<LorebookEntry> Entries { get; init; } = [];
}
