namespace AIWriter.Domain.Bots;

public sealed class LorebookEntry
{
    public string Title { get; init; } = string.Empty;

    public IReadOnlyList<string> Keywords { get; init; } = [];

    public string Description { get; init; } = string.Empty;
}
