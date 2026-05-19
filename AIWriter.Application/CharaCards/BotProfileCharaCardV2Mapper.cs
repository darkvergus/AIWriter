using System.Diagnostics;
using AIWriter.Domain.Bots;

namespace AIWriter.Application.CharaCards;

public static class BotProfileCharaCardV2Mapper
{
    public static CharaCardV2 ToCharaCardV2(BotProfile? botProfile)
    {
        BotProfile safeBotProfile = botProfile ?? new BotProfile();
        CharacterSheet characterSheet = safeBotProfile.CharacterSheet;
        Scenario scenario = safeBotProfile.Scenario;
        InitialMessage initialMessage = safeBotProfile.InitialMessage;
        Lorebook lorebook = safeBotProfile.Lorebook;

        CharaCardV2 charaCardV2 = new()
        {
            Spec = "chara_card_v2",
            SpecVersion = "2.0",
            Data = new()
            {
                Name = NormalizeString(characterSheet.Name),
                Description = NormalizeString(characterSheet.Details),
                Personality = string.Empty,
                FirstMessage = NormalizeString(initialMessage.Content),
                Avatar = string.Empty,
                MessageExample = NormalizeString(characterSheet.DialogueExample),
                Scenario = NormalizeString(scenario.Description),
                CreatorNotes = string.Empty,
                SystemPrompt = string.Empty,
                PostHistoryInstructions = string.Empty,
                AlternateGreetings = CleanStringList(safeBotProfile.AlternateGreetings),
                Tags = CleanStringList(safeBotProfile.Tags),
                Creator = string.Empty,
                CharacterVersion = string.Empty,
                Extensions = new(),
                CharacterBook = CreateCharacterBook(lorebook)
            }
        };

        return charaCardV2;
    }

    public static BotProfile ToBotProfile(CharaCardV2? charaCardV2)
    {
        CharaCardV2 safeCharaCardV2 = charaCardV2 ?? new CharaCardV2();
        CharaCardV2Data data = safeCharaCardV2.Data ?? new CharaCardV2Data();
        CharaCardV2CharacterBook characterBook = data.CharacterBook ?? new CharaCardV2CharacterBook();

        List<LorebookEntry> lorebookEntries = CreateLorebookEntries(characterBook.Entries);

        BotProfile botProfile = new()
        {
            CharacterSheet = new()
            {
                Name = NormalizeString(data.Name),
                Details = NormalizeString(data.Description),
                DialogueExample = NormalizeString(data.MessageExample)
            },
            Scenario = new()
            {
                Title = NormalizeString(data.Name),
                Description = NormalizeString(data.Scenario)
            },
            InitialMessage = new()
            {
                Content = NormalizeString(data.FirstMessage)
            },
            Lorebook = new()
            {
                Title = NormalizeString(characterBook.Name),
                Entries = lorebookEntries
            },
            AlternateGreetings = CleanStringList(data.AlternateGreetings),
            Tags = CleanStringList(data.Tags)
        };

        return botProfile;
    }

    private static CharaCardV2CharacterBook CreateCharacterBook(Lorebook? lorebook)
    {
        Lorebook safeLorebook = lorebook ?? new Lorebook();

        List<CharaCardV2CharacterBookEntry> entries = CreateCharacterBookEntries(safeLorebook.Entries);

        CharaCardV2CharacterBook characterBook = new()
        {
            Name = NormalizeString(safeLorebook.Title),
            Description = string.Empty,
            ScanDepth = 50,
            TokenBudget = 1512,
            RecursiveScanning = false,
            Extensions = new(),
            Entries = entries
        };

        return characterBook;
    }

    private static List<CharaCardV2CharacterBookEntry> CreateCharacterBookEntries(IEnumerable<LorebookEntry>? lorebookEntries)
    {
        List<CharaCardV2CharacterBookEntry> characterBookEntries = [];

        if (lorebookEntries is null)
        {
            return characterBookEntries;
        }

        foreach (LorebookEntry lorebookEntry in lorebookEntries)
        {
            if (IsLorebookEntryEmpty(lorebookEntry))
            {
                continue;
            }

            CharaCardV2CharacterBookEntry characterBookEntry = CreateCharacterBookEntry(lorebookEntry, characterBookEntries.Count + 1);
            characterBookEntries.Add(characterBookEntry);
        }

        return characterBookEntries;
    }

    private static List<LorebookEntry> CreateLorebookEntries(IEnumerable<CharaCardV2CharacterBookEntry?>? characterBookEntries)
    {
        List<LorebookEntry> lorebookEntries = [];

        if (characterBookEntries is null)
        {
            return lorebookEntries;
        }

        foreach (CharaCardV2CharacterBookEntry? characterBookEntry in characterBookEntries)
        {
            if (characterBookEntry is null)
            {
                continue;
            }

            LorebookEntry lorebookEntry = CreateLorebookEntry(characterBookEntry);

            if (IsLorebookEntryEmpty(lorebookEntry))
            {
                continue;
            }

            lorebookEntries.Add(lorebookEntry);
        }

        return lorebookEntries;
    }

    private static CharaCardV2CharacterBookEntry CreateCharacterBookEntry(LorebookEntry lorebookEntry, int entryId)
    {
        CharaCardV2CharacterBookEntry characterBookEntry = new()
        {
            Name = NormalizeString(lorebookEntry.Title),
            Keys = CleanStringList(lorebookEntry.Keywords),
            SecondaryKeys = [],
            Content = NormalizeString(lorebookEntry.Description),
            Enabled = true,
            InsertionOrder = 100,
            CaseSensitive = false,
            Priority = 10,
            Id = entryId,
            Comment = NormalizeString(lorebookEntry.Title),
            Selective = true,
            Constant = false,
            Position = "before_char",
            Extensions = new(),
            Probability = 100,
            SelectiveLogic = 0
        };

        return characterBookEntry;
    }

    private static LorebookEntry CreateLorebookEntry(CharaCardV2CharacterBookEntry characterBookEntry)
    {
        LorebookEntry lorebookEntry = new()
        {
            Title = NormalizeString(characterBookEntry.Name),
            Keywords = CleanStringList(characterBookEntry.Keys),
            Description = NormalizeString(characterBookEntry.Content)
        };

        return lorebookEntry;
    }

    private static IReadOnlyList<string> CleanStringList(IEnumerable<string?>? values)
    {
        List<string> cleanValues = [];

        if (values is null)
        {
            return cleanValues;
        }

        cleanValues.AddRange(values.Where(value => !string.IsNullOrWhiteSpace(value)).Select(value =>
        {
            Debug.Assert(value != null, nameof(value) + " != null");

            return value.Trim();
        }));

        return cleanValues;
    }

    private static bool IsLorebookEntryEmpty(LorebookEntry lorebookEntry)
    {
        bool isTitleEmpty = string.IsNullOrWhiteSpace(lorebookEntry.Title);
        bool isDescriptionEmpty = string.IsNullOrWhiteSpace(lorebookEntry.Description);
        bool areKeywordsEmpty = lorebookEntry.Keywords.All(string.IsNullOrWhiteSpace);

        return isTitleEmpty && isDescriptionEmpty && areKeywordsEmpty;
    }

    private static string NormalizeString(string? value) => value ?? string.Empty;
}