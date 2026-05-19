using AIWriter.Application.Characters;
using AIWriter.Application.Characters.Interfaces;
using AIWriter.Domain.Bots;
using AIWriter.Infrastructure.Characters;
using Shouldly;
using Xunit;

namespace AIWriter.Tests;

public sealed class LocalCharacterLibraryServiceTests
{
    [Fact]
    public async Task SaveAsyncCreatesSavedCharacterFilesAndListEntry()
    {
        string characterLibraryDirectoryPath = CreateTestDirectoryPath();

        try
        {
            LocalCharacterLibraryService service = CreateService(characterLibraryDirectoryPath);
            BotProfile botProfile = TestData.CreateValidBotProfile();

            SavedCharacterDocument savedCharacterDocument = await service.SaveAsync(null, botProfile);
            IReadOnlyList<SavedCharacterSummary> savedCharacterSummaries = await service.ListAsync();

            savedCharacterDocument.Summary.Id.ShouldNotBeEmpty();
            savedCharacterDocument.Summary.Name.ShouldBe("Mira");
            savedCharacterDocument.Format.ShouldBe("aiwriter_draft");
            savedCharacterDocument.FormatVersion.ShouldBe(1);
            File.Exists(Path.Combine(characterLibraryDirectoryPath, savedCharacterDocument.Summary.Id, "character.json")).ShouldBeTrue();
            File.Exists(Path.Combine(characterLibraryDirectoryPath, savedCharacterDocument.Summary.Id, "metadata.json")).ShouldBeTrue();
            savedCharacterSummaries.Count.ShouldBe(1);
            savedCharacterSummaries[0].Id.ShouldBe(savedCharacterDocument.Summary.Id);
        }
        finally
        {
            DeleteDirectoryIfExists(characterLibraryDirectoryPath);
        }
    }

    [Fact]
    public async Task LoadAsyncRestoresSavedCharacterProfile()
    {
        string characterLibraryDirectoryPath = CreateTestDirectoryPath();

        try
        {
            LocalCharacterLibraryService service = CreateService(characterLibraryDirectoryPath);
            BotProfile botProfile = TestData.CreateValidBotProfile();
            SavedCharacterDocument savedCharacterDocument = await service.SaveAsync(null, botProfile);

            SavedCharacterDocument? loadedSavedCharacterDocument = await service.LoadAsync(savedCharacterDocument.Summary.Id);

            loadedSavedCharacterDocument.ShouldNotBeNull();
            loadedSavedCharacterDocument.Format.ShouldBe("aiwriter_draft");
            loadedSavedCharacterDocument.BotProfile.CharacterSheet.Name.ShouldBe("Mira");
            loadedSavedCharacterDocument.BotProfile.CharacterSheet.Details.ShouldBe(botProfile.CharacterSheet.Details);
        }
        finally
        {
            DeleteDirectoryIfExists(characterLibraryDirectoryPath);
        }
    }

    [Fact]
    public async Task LoadAsyncRestoresLegacyRawBotProfileFile()
    {
        string characterLibraryDirectoryPath = CreateTestDirectoryPath();

        try
        {
            BotProfile botProfile = TestData.CreateValidBotProfile();
            string savedCharacterId = "legacy-character";
            string characterDirectoryPath = Path.Combine(characterLibraryDirectoryPath, savedCharacterId);
            Directory.CreateDirectory(characterDirectoryPath);

            SavedCharacterSummary savedCharacterSummary = new()
            {
                Id = savedCharacterId,
                Name = "Legacy Character",
                Tags = [],
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };

            await File.WriteAllTextAsync(Path.Combine(characterDirectoryPath, "metadata.json"), System.Text.Json.JsonSerializer.Serialize(savedCharacterSummary, new System.Text.Json.JsonSerializerOptions
            {
                PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase,
                WriteIndented = true
            }));

            await File.WriteAllTextAsync(Path.Combine(characterDirectoryPath, "character.json"), System.Text.Json.JsonSerializer.Serialize(botProfile, new System.Text.Json.JsonSerializerOptions
            {
                PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase,
                WriteIndented = true
            }));

            LocalCharacterLibraryService service = CreateService(characterLibraryDirectoryPath);

            SavedCharacterDocument? loadedSavedCharacterDocument = await service.LoadAsync(savedCharacterId);

            loadedSavedCharacterDocument.ShouldNotBeNull();
            loadedSavedCharacterDocument.BotProfile.CharacterSheet.Name.ShouldBe("Mira");
            loadedSavedCharacterDocument.Format.ShouldBe("aiwriter_draft");
        }
        finally
        {
            DeleteDirectoryIfExists(characterLibraryDirectoryPath);
        }
    }

    [Fact]
    public async Task SaveAsyncOverwritesExistingCharacterWhenIdIsProvided()
    {
        string characterLibraryDirectoryPath = CreateTestDirectoryPath();

        try
        {
            LocalCharacterLibraryService service = CreateService(characterLibraryDirectoryPath);
            SavedCharacterDocument savedCharacterDocument = await service.SaveAsync(null, TestData.CreateValidBotProfile());
            BotProfile updatedBotProfile = new()
            {
                CharacterSheet = new()
                {
                    Name = "Mira Updated",
                    Details = "Updated details.",
                    DialogueExample = "Updated dialogue."
                },
                Scenario = new()
                {
                    Title = "Updated Scenario",
                    Description = "Updated scenario description."
                },
                InitialMessage = new()
                {
                    Content = "Updated initial message."
                },
                Lorebook = new()
                {
                    Title = "Updated Lorebook",
                    Entries = []
                },
                Tags = ["updated"]
            };

            SavedCharacterDocument updatedSavedCharacterDocument = await service.SaveAsync(savedCharacterDocument.Summary.Id, updatedBotProfile);
            IReadOnlyList<SavedCharacterSummary> savedCharacterSummaries = await service.ListAsync();
            SavedCharacterDocument? loadedSavedCharacterDocument = await service.LoadAsync(savedCharacterDocument.Summary.Id);

            updatedSavedCharacterDocument.Summary.Id.ShouldBe(savedCharacterDocument.Summary.Id);
            savedCharacterSummaries.Count.ShouldBe(1);
            loadedSavedCharacterDocument.ShouldNotBeNull();
            loadedSavedCharacterDocument.BotProfile.CharacterSheet.Name.ShouldBe("Mira Updated");
            loadedSavedCharacterDocument.Summary.Tags.ShouldBe(["updated"]);
        }
        finally
        {
            DeleteDirectoryIfExists(characterLibraryDirectoryPath);
        }
    }

    [Fact]
    public async Task DeleteAsyncRemovesSavedCharacter()
    {
        string characterLibraryDirectoryPath = CreateTestDirectoryPath();

        try
        {
            LocalCharacterLibraryService service = CreateService(characterLibraryDirectoryPath);
            SavedCharacterDocument savedCharacterDocument = await service.SaveAsync(null, TestData.CreateValidBotProfile());

            await service.DeleteAsync(savedCharacterDocument.Summary.Id);
            IReadOnlyList<SavedCharacterSummary> savedCharacterSummaries = await service.ListAsync();

            savedCharacterSummaries.ShouldBeEmpty();
            Directory.Exists(Path.Combine(characterLibraryDirectoryPath, savedCharacterDocument.Summary.Id)).ShouldBeFalse();
        }
        finally
        {
            DeleteDirectoryIfExists(characterLibraryDirectoryPath);
        }
    }

    [Fact]
    public async Task ListAsyncSkipsCorruptedEntries()
    {
        string characterLibraryDirectoryPath = CreateTestDirectoryPath();

        try
        {
            string corruptedCharacterDirectoryPath = Path.Combine(characterLibraryDirectoryPath, "corrupted-character");
            Directory.CreateDirectory(corruptedCharacterDirectoryPath);
            await File.WriteAllTextAsync(Path.Combine(corruptedCharacterDirectoryPath, "metadata.json"), "not-json");
            await File.WriteAllTextAsync(Path.Combine(corruptedCharacterDirectoryPath, "character.json"), "{}");

            LocalCharacterLibraryService service = CreateService(characterLibraryDirectoryPath);

            IReadOnlyList<SavedCharacterSummary> savedCharacterSummaries = await service.ListAsync();

            savedCharacterSummaries.ShouldBeEmpty();
        }
        finally
        {
            DeleteDirectoryIfExists(characterLibraryDirectoryPath);
        }
    }

    private static LocalCharacterLibraryService CreateService(string characterLibraryDirectoryPath)
    {
        TestCharacterLibraryPathProvider characterLibraryPathProvider = new(characterLibraryDirectoryPath);
        LocalCharacterLibraryService service = new(characterLibraryPathProvider, TimeProvider.System);

        return service;
    }

    private static string CreateTestDirectoryPath()
    {
        string testDirectoryPath = Path.Combine(Path.GetTempPath(), "AIWriter.Tests", Guid.NewGuid().ToString("N"));

        return testDirectoryPath;
    }

    private static void DeleteDirectoryIfExists(string directoryPath)
    {
        if (Directory.Exists(directoryPath))
        {
            Directory.Delete(directoryPath, true);
        }
    }

    private sealed class TestCharacterLibraryPathProvider(string characterLibraryDirectoryPath) : ICharacterLibraryPathProvider
    {
        public string GetCharacterLibraryDirectoryPath() => characterLibraryDirectoryPath;
    }
}