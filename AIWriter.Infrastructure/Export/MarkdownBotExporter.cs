using AIWriter.Application.Export.Interfaces;
using AIWriter.Application.Markdown;
using AIWriter.Domain.Bots;

namespace AIWriter.Infrastructure.Export;

public sealed class MarkdownBotExporter : IBotExporter
{
    public ExportFormat Format => ExportFormat.Markdown;

    public string FileExtension => ".md";

    public string Export(PreparedBot preparedBot)
    {
        string markdown = BotMarkdownFormatter.Format(preparedBot.BotProfile);

        return markdown;
    }
}