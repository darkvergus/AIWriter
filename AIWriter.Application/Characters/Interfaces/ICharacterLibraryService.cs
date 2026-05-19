using AIWriter.Domain.Bots;

namespace AIWriter.Application.Characters.Interfaces;

public interface ICharacterLibraryService
{
    string CharacterLibraryDirectoryPath { get; }

    Task<IReadOnlyList<SavedCharacterSummary>> ListAsync(CancellationToken cancellationToken = default);

    Task<SavedCharacterDocument?> LoadAsync(string characterId, CancellationToken cancellationToken = default);

    Task<SavedCharacterDocument> SaveAsync(string? characterId, BotProfile botProfile, CancellationToken cancellationToken = default);

    Task DeleteAsync(string characterId, CancellationToken cancellationToken = default);
}
