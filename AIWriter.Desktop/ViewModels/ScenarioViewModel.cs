using CommunityToolkit.Mvvm.ComponentModel;

namespace AIWriter.Desktop.ViewModels;

public sealed class ScenarioViewModel : ObservableObject
{
    public string Title
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    public string Description
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;
}
