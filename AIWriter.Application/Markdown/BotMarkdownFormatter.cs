using System.Text;
using AIWriter.Domain.Bots;

namespace AIWriter.Application.Markdown;

public static class BotMarkdownFormatter
{
    public static string Format(BotProfile botProfile)
    {
        StringBuilder markdownBuilder = new();

        markdownBuilder.AppendLine("# Character");
        markdownBuilder.AppendLine();

        AppendSection(markdownBuilder, "Name", botProfile.CharacterSheet.Name);
        AppendSection(markdownBuilder, "Details", botProfile.CharacterSheet.Details);
        AppendSection(markdownBuilder, "Dialogue Example", botProfile.CharacterSheet.DialogueExample);

        if (botProfile.Tags.Count > 0)
        {
            AppendSection(markdownBuilder, "Tags", string.Join(", ", botProfile.Tags));
        }

        markdownBuilder.AppendLine("# Scenario");
        markdownBuilder.AppendLine();
        AppendContent(markdownBuilder, botProfile.Scenario.Description);
        markdownBuilder.AppendLine();

        markdownBuilder.AppendLine("# Initial Message");
        markdownBuilder.AppendLine();
        AppendContent(markdownBuilder, botProfile.InitialMessage.Content);
        markdownBuilder.AppendLine();

        if (botProfile.AlternateGreetings.Count > 0)
        {
            markdownBuilder.AppendLine("# Alternate Greetings");
            markdownBuilder.AppendLine();

            for (int alternateGreetingIndex = 0; alternateGreetingIndex < botProfile.AlternateGreetings.Count; alternateGreetingIndex++)
            {
                markdownBuilder.AppendLine($"## Alternate Greeting {alternateGreetingIndex + 1}");
                markdownBuilder.AppendLine();
                AppendContent(markdownBuilder, botProfile.AlternateGreetings[alternateGreetingIndex]);
                markdownBuilder.AppendLine();
            }
        }

        if (HasLorebookContent(botProfile.Lorebook))
        {
            markdownBuilder.AppendLine("# Lorebook");
            markdownBuilder.AppendLine();
            markdownBuilder.AppendLine($"## {CreateFallbackTitle(botProfile.Lorebook.Title, "Untitled Lorebook")}");
            markdownBuilder.AppendLine();

            foreach (LorebookEntry lorebookEntry in botProfile.Lorebook.Entries)
            {
                markdownBuilder.AppendLine($"### {CreateFallbackTitle(lorebookEntry.Title, "Untitled Entry")}");
                markdownBuilder.AppendLine();
                markdownBuilder.AppendLine($"Keywords: {string.Join(", ", lorebookEntry.Keywords.Select(keyword => keyword.Trim()).Where(keyword => !string.IsNullOrWhiteSpace(keyword)))}");
                markdownBuilder.AppendLine();
                AppendContent(markdownBuilder, lorebookEntry.Description);
                markdownBuilder.AppendLine();
            }
        }

        string markdown = markdownBuilder.ToString().TrimEnd();

        return markdown;
    }

    private static void AppendSection(StringBuilder markdownBuilder, string title, string content)
    {
        markdownBuilder.AppendLine($"## {CreateFallbackTitle(title, "Untitled Section")}");
        markdownBuilder.AppendLine();
        AppendContent(markdownBuilder, content);
        markdownBuilder.AppendLine();
    }

    private static void AppendContent(StringBuilder markdownBuilder, string content)
    {
        string trimmedContent = content.Trim();

        if (string.IsNullOrWhiteSpace(trimmedContent))
        {
            markdownBuilder.AppendLine();
            return;
        }

        markdownBuilder.AppendLine(trimmedContent);
    }

    private static bool HasLorebookContent(Lorebook lorebook)
    {
        if (!string.IsNullOrWhiteSpace(lorebook.Title))
        {
            return true;
        }

        return lorebook.Entries.Count > 0;
    }

    private static string CreateFallbackTitle(string title, string fallbackTitle) => string.IsNullOrWhiteSpace(title) ? fallbackTitle : title.Trim();
}