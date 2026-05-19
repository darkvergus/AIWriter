using CommunityToolkit.Mvvm.ComponentModel;

namespace AIWriter.Desktop.ViewModels;

public sealed class CharacterSheetViewModel : ObservableObject
{
    public string Name
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    public string Details
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    public string DialogueExample
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;
}
