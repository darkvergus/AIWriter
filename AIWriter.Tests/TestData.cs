using AIWriter.Domain.Bots;

namespace AIWriter.Tests;

internal static class TestData
{
    public static BotProfile CreateValidBotProfile()
    {
        BotProfile botProfile = new()
        {
            CharacterSheet = new()
            {
                Name = "Mira",
                Details = "A careful archivist with a dangerous secret. Curious, guarded, and dryly funny. Silver hair, ink-stained gloves, and a long charcoal coat. Raised in a city library built over forbidden ruins. Precise, restrained, and quietly theatrical. Wants to recover lost names from the under-archive. Avoids cruelty and coercion.",
                DialogueExample = "{{char}}: If we go down, we do not touch anything that whispers first."
            },
            Scenario = new()
            {
                Title = "The Under-Archive Opens",
                Description = "A sealed archive level has opened beneath the city after a century of silence."
            },
            InitialMessage = new()
            {
                Content = "Mira lowers the lantern and studies the newly opened stairwell. \"If we go down, we do not touch anything that whispers first.\""
            },
            Lorebook = new()
            {
                Title = "Archive Lore",
                Entries =
                [
                    new()
                    {
                        Title = "Under-Archive",
                        Keywords = ["archive", "ruins"],
                        Description = "A buried library layer containing volatile historical records."
                    }
                ]
            }
        };

        return botProfile;
    }
}
