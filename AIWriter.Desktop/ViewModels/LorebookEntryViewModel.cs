using CommunityToolkit.Mvvm.ComponentModel;

namespace AIWriter.Desktop.ViewModels;

public sealed class LorebookEntryViewModel : ObservableObject
{
    public string Title
    {
        get;
        set
        {
            string normalizedTitle = value ?? string.Empty;

            if (SetProperty(ref field, normalizedTitle))
            {
                OnPropertyChanged(nameof(DisplayTitle));
            }
        }
    } = string.Empty;

    public string KeywordsText
    {
        get;
        set
        {
            string normalizedKeywordsText = value ?? string.Empty;
            SetProperty(ref field, normalizedKeywordsText);
        }
    } = string.Empty;

    public string Description
    {
        get;
        set
        {
            string normalizedDescription = value ?? string.Empty;
            SetProperty(ref field, normalizedDescription);
        }
    } = string.Empty;

    public string DisplayTitle => string.IsNullOrWhiteSpace(Title) ? "Lorebook Entry" : Title.Trim();
}