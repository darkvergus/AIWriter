using AIWriter.Application.Characters.Interfaces;

namespace AIWriter.Infrastructure.Characters;

public sealed class LocalApplicationDataCharacterLibraryPathProvider : ICharacterLibraryPathProvider
{
    public string GetCharacterLibraryDirectoryPath()
    {
        string localApplicationDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string characterLibraryDirectoryPath = Path.Combine(localApplicationDataPath, "AIWriter", "Characters");

        return characterLibraryDirectoryPath;
    }
}
