using System.Text;
using System.Text.Json;
using AIWriter.Application.Characters;
using AIWriter.Application.Characters.Interfaces;
using AIWriter.Domain.Bots;

namespace AIWriter.Infrastructure.Characters;

public sealed class LocalCharacterLibraryService(ICharacterLibraryPathProvider characterLibraryPathProvider, TimeProvider timeProvider) : ICharacterLibraryService
{
    private const string CharacterFileName = "character.json";
    private const string MetadataFileName = "metadata.json";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    public string CharacterLibraryDirectoryPath => characterLibraryPathProvider.GetCharacterLibraryDirectoryPath();

    public async Task<IReadOnlyList<SavedCharacterSummary>> ListAsync(CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(CharacterLibraryDirectoryPath);

        List<SavedCharacterSummary> savedCharacterSummaries = [];

        foreach (string characterDirectoryPath in Directory.EnumerateDirectories(CharacterLibraryDirectoryPath))
        {
            SavedCharacterSummary? savedCharacterSummary = await TryReadSavedCharacterSummaryAsync(characterDirectoryPath, cancellationToken);

            if (savedCharacterSummary is null)
            {
                continue;
            }

            string characterFilePath = Path.Combine(characterDirectoryPath, CharacterFileName);

            if (!File.Exists(characterFilePath))
            {
                continue;
            }

            savedCharacterSummaries.Add(savedCharacterSummary);
        }

        List<SavedCharacterSummary> orderedSavedCharacterSummaries =
        [
            .. savedCharacterSummaries
                .OrderByDescending(savedCharacterSummary => savedCharacterSummary.UpdatedAt)
                .ThenBy(savedCharacterSummary => savedCharacterSummary.Name, StringComparer.OrdinalIgnoreCase)
        ];

        return orderedSavedCharacterSummaries;
    }

    public async Task<SavedCharacterDocument?> LoadAsync(string characterId, CancellationToken cancellationToken = default)
    {
        if (!IsSafeCharacterId(characterId))
        {
            return null;
        }

        string characterDirectoryPath = CreateCharacterDirectoryPath(characterId);
        SavedCharacterSummary? savedCharacterSummary = await TryReadSavedCharacterSummaryAsync(characterDirectoryPath, cancellationToken);
        SavedCharacterDraftDocument? savedCharacterDraftDocument = await TryReadSavedCharacterDraftDocumentAsync(characterDirectoryPath, cancellationToken);

        if (savedCharacterSummary is null || savedCharacterDraftDocument is null)
        {
            return null;
        }

        SavedCharacterDocument savedCharacterDocument = new()
        {
            Summary = savedCharacterSummary,
            BotProfile = savedCharacterDraftDocument.BotProfile,
            Format = savedCharacterDraftDocument.Format,
            FormatVersion = savedCharacterDraftDocument.FormatVersion,
            SavedAt = savedCharacterDraftDocument.SavedAt
        };

        return savedCharacterDocument;
    }

    public async Task<SavedCharacterDocument> SaveAsync(string? characterId, BotProfile botProfile, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(CharacterLibraryDirectoryPath);

        string savedCharacterId = string.IsNullOrWhiteSpace(characterId) ? CreateCharacterId(botProfile.CharacterSheet.Name) : characterId.Trim();

        if (!IsSafeCharacterId(savedCharacterId))
        {
            savedCharacterId = CreateCharacterId(botProfile.CharacterSheet.Name);
        }

        string characterDirectoryPath = CreateCharacterDirectoryPath(savedCharacterId);
        Directory.CreateDirectory(characterDirectoryPath);

        SavedCharacterSummary? existingSavedCharacterSummary = await TryReadSavedCharacterSummaryAsync(characterDirectoryPath, cancellationToken);
        DateTimeOffset savedAt = timeProvider.GetUtcNow();
        DateTimeOffset createdAt = existingSavedCharacterSummary?.CreatedAt ?? savedAt;

        SavedCharacterSummary savedCharacterSummary = new()
        {
            Id = savedCharacterId,
            Name = CreateCharacterName(botProfile),
            Tags = CleanTags(botProfile.Tags),
            CreatedAt = createdAt,
            UpdatedAt = savedAt
        };

        SavedCharacterDraftDocument savedCharacterDraftDocument = new()
        {
            Format = "aiwriter_draft",
            FormatVersion = 1,
            SavedAt = savedAt,
            BotProfile = botProfile
        };

        string metadataFilePath = Path.Combine(characterDirectoryPath, MetadataFileName);
        string characterFilePath = Path.Combine(characterDirectoryPath, CharacterFileName);

        string metadataJson = JsonSerializer.Serialize(savedCharacterSummary, SerializerOptions);
        string characterJson = JsonSerializer.Serialize(savedCharacterDraftDocument, SerializerOptions);

        await File.WriteAllTextAsync(metadataFilePath, metadataJson, cancellationToken);
        await File.WriteAllTextAsync(characterFilePath, characterJson, cancellationToken);

        SavedCharacterDocument savedCharacterDocument = new()
        {
            Summary = savedCharacterSummary,
            BotProfile = botProfile,
            Format = savedCharacterDraftDocument.Format,
            FormatVersion = savedCharacterDraftDocument.FormatVersion,
            SavedAt = savedCharacterDraftDocument.SavedAt
        };

        return savedCharacterDocument;
    }

    public Task DeleteAsync(string characterId, CancellationToken cancellationToken = default)
    {
        if (!IsSafeCharacterId(characterId))
        {
            return Task.CompletedTask;
        }

        string characterDirectoryPath = CreateCharacterDirectoryPath(characterId);

        if (Directory.Exists(characterDirectoryPath))
        {
            Directory.Delete(characterDirectoryPath, true);
        }

        return Task.CompletedTask;
    }

    private async Task<SavedCharacterSummary?> TryReadSavedCharacterSummaryAsync(string characterDirectoryPath, CancellationToken cancellationToken)
    {
        string metadataFilePath = Path.Combine(characterDirectoryPath, MetadataFileName);

        if (!File.Exists(metadataFilePath))
        {
            return null;
        }

        try
        {
            string metadataJson = await File.ReadAllTextAsync(metadataFilePath, cancellationToken);
            SavedCharacterSummary? savedCharacterSummary = JsonSerializer.Deserialize<SavedCharacterSummary>(metadataJson, SerializerOptions);

            if (savedCharacterSummary is null || string.IsNullOrWhiteSpace(savedCharacterSummary.Id))
            {
                return null;
            }

            return savedCharacterSummary;
        }
        catch (JsonException)
        {
            return null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private async Task<SavedCharacterDraftDocument?> TryReadSavedCharacterDraftDocumentAsync(string characterDirectoryPath, CancellationToken cancellationToken)
    {
        string characterFilePath = Path.Combine(characterDirectoryPath, CharacterFileName);

        if (!File.Exists(characterFilePath))
        {
            return null;
        }

        try
        {
            string characterJson = await File.ReadAllTextAsync(characterFilePath, cancellationToken);

            using JsonDocument jsonDocument = JsonDocument.Parse(characterJson);

            if (jsonDocument.RootElement.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            if (HasJsonProperty(jsonDocument.RootElement, "format") && HasJsonProperty(jsonDocument.RootElement, "botProfile"))
            {
                SavedCharacterDraftDocument? savedCharacterDraftDocument = JsonSerializer.Deserialize<SavedCharacterDraftDocument>(characterJson, SerializerOptions);

                return savedCharacterDraftDocument?.BotProfile is null ? null : savedCharacterDraftDocument;
            }

            if (HasJsonProperty(jsonDocument.RootElement, "botProfile"))
            {
                PreparedBot? preparedBot = JsonSerializer.Deserialize<PreparedBot>(characterJson, SerializerOptions);

                if (preparedBot?.BotProfile is null)
                {
                    return null;
                }

                return new()
                {
                    Format = "aiwriter_draft",
                    FormatVersion = 1,
                    SavedAt = timeProvider.GetUtcNow(),
                    BotProfile = preparedBot.BotProfile
                };
            }

            if (!HasJsonProperty(jsonDocument.RootElement, "characterSheet") && !HasJsonProperty(jsonDocument.RootElement, "CharacterSheet"))
            {
                return null;
            }

            BotProfile? legacyBotProfile = JsonSerializer.Deserialize<BotProfile>(characterJson, SerializerOptions);

            if (legacyBotProfile is null)
            {
                return null;
            }

            return new()
            {
                Format = "aiwriter_draft",
                FormatVersion = 1,
                SavedAt = timeProvider.GetUtcNow(),
                BotProfile = legacyBotProfile
            };

        }
        catch (JsonException)
        {
            return null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private string CreateCharacterDirectoryPath(string characterId)
    {
        string characterDirectoryPath = Path.Combine(CharacterLibraryDirectoryPath, characterId);

        return characterDirectoryPath;
    }

    private static string CreateCharacterId(string characterName)
    {
        string characterNameSlug = CreateCharacterNameSlug(characterName);
        string characterIdSuffix = Guid.NewGuid().ToString("N")[..8];
        string characterId = $"{characterNameSlug}-{characterIdSuffix}";

        return characterId;
    }

    private static string CreateCharacterNameSlug(string characterName)
    {
        string safeCharacterName = string.IsNullOrWhiteSpace(characterName) ? "character" : characterName.Trim();
        StringBuilder characterNameSlugBuilder = new();
        bool didAppendSeparator = false;

        foreach (char characterNameCharacter in safeCharacterName)
        {
            if (char.IsLetterOrDigit(characterNameCharacter))
            {
                characterNameSlugBuilder.Append(char.ToLowerInvariant(characterNameCharacter));
                didAppendSeparator = false;
                continue;
            }

            if (didAppendSeparator || characterNameSlugBuilder.Length == 0)
            {
                continue;
            }

            characterNameSlugBuilder.Append('-');
            didAppendSeparator = true;
        }

        string characterNameSlug = characterNameSlugBuilder.ToString().Trim('-');

        return string.IsNullOrWhiteSpace(characterNameSlug) ? "character" : characterNameSlug;
    }

    private static bool IsSafeCharacterId(string characterId)
    {
        if (string.IsNullOrWhiteSpace(characterId))
        {
            return false;
        }

        return !characterId.Contains("..", StringComparison.Ordinal) && characterId.All(characterIdCharacter => char.IsLetterOrDigit(characterIdCharacter) || characterIdCharacter == '-');
    }

    private static string CreateCharacterName(BotProfile botProfile)
    {
        if (!string.IsNullOrWhiteSpace(botProfile.CharacterSheet.Name))
        {
            return botProfile.CharacterSheet.Name.Trim();
        }

        return !string.IsNullOrWhiteSpace(botProfile.Scenario.Title) ? botProfile.Scenario.Title.Trim() : "Untitled Character";
    }

    private static IReadOnlyList<string> CleanTags(IReadOnlyList<string> tags)
    {
        List<string> cleanTags =
        [
            .. tags
                .Select(tag => tag.Trim())
                .Where(tag => !string.IsNullOrWhiteSpace(tag))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(tag => tag, StringComparer.OrdinalIgnoreCase)
        ];

        return cleanTags;
    }

    private static bool HasJsonProperty(JsonElement jsonElement, string propertyName) => jsonElement.TryGetProperty(propertyName, out JsonElement _);
}