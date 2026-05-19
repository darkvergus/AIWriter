using AIWriter.Domain.Bots;
using AIWriter.Infrastructure.Export;
using Shouldly;
using Xunit;

namespace AIWriter.Tests;

public sealed class JsonBotExporterTests
{
    [Fact]
    public void ExportReturnsCharaCardV2Json()
    {
        JsonBotExporter exporter = new();
        PreparedBot preparedBot = new()
        {
            BotProfile = TestData.CreateValidBotProfile(),
            PreparedAt = DateTimeOffset.Parse("2026-04-25T00:00:00+00:00")
        };

        string exportedContent = exporter.Export(preparedBot);

        exportedContent.ShouldContain("\"spec\": \"chara_card_v2\"");
        exportedContent.ShouldContain("\"spec_version\": \"2.0\"");
        exportedContent.ShouldContain("\"character_book\"");
        exportedContent.ShouldContain("Mira");
    }
}
