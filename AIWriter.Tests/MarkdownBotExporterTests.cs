using AIWriter.Domain.Bots;
using AIWriter.Infrastructure.Export;
using Shouldly;
using Xunit;

namespace AIWriter.Tests;

public sealed class MarkdownBotExporterTests
{
    [Fact]
    public void ExportReturnsStructuredMarkdown()
    {
        MarkdownBotExporter exporter = new();
        PreparedBot preparedBot = new()
        {
            BotProfile = TestData.CreateValidBotProfile(),
            PreparedAt = DateTimeOffset.Parse("2026-04-25T00:00:00+00:00")
        };

        string exportedContent = exporter.Export(preparedBot);

        exportedContent.ShouldContain("# Character");
        exportedContent.ShouldContain("## Details");
        exportedContent.ShouldContain("## Dialogue Example");
        exportedContent.ShouldContain("# Scenario");
        exportedContent.ShouldContain("# Initial Message");
        exportedContent.ShouldContain("# Lorebook");
        exportedContent.ShouldContain("Keywords: archive, ruins");
    }
}
