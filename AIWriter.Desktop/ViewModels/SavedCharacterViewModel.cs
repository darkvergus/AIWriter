using AIWriter.Application.Characters;

namespace AIWriter.Desktop.ViewModels;

public sealed class SavedCharacterViewModel(SavedCharacterSummary savedCharacterSummary)
{
    public string Id { get; } = savedCharacterSummary.Id;

    public string Name { get; } = savedCharacterSummary.Name;

    public string TagsText { get; } = string.Join(", ", savedCharacterSummary.Tags);

    public string UpdatedAtText { get; } = savedCharacterSummary.UpdatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm");

    public string DisplayTitle => string.IsNullOrWhiteSpace(Name) ? "Untitled Character" : Name;

    public string DisplaySubtitle => string.IsNullOrWhiteSpace(TagsText) ? UpdatedAtText : $"{TagsText} - {UpdatedAtText}";
}
