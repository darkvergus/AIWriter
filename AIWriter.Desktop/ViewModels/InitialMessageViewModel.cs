using CommunityToolkit.Mvvm.ComponentModel;

namespace AIWriter.Desktop.ViewModels;

public sealed class InitialMessageViewModel : ObservableObject
{
    public string Content
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;
}
