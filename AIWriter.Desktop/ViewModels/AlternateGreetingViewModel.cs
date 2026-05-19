using CommunityToolkit.Mvvm.ComponentModel;

namespace AIWriter.Desktop.ViewModels;

public sealed class AlternateGreetingViewModel : ObservableObject
{
    public string Content
    {
        get;
        set
        {
            string normalizedContent = value ?? string.Empty;

            if (SetProperty(ref field, normalizedContent))
            {
                OnPropertyChanged(nameof(DisplayTitle));
            }
        }
    } = string.Empty;

    public string DisplayTitle
    {
        get
        {
            string trimmedContent = Content.Trim();

            if (string.IsNullOrWhiteSpace(trimmedContent))
            {
                return "Alternate Greeting";
            }

            return trimmedContent.Length <= 48 ? trimmedContent : $"{trimmedContent[..48]}...";
        }
    }
}