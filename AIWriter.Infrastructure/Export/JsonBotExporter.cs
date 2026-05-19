using System.Text.Json;
using AIWriter.Application.CharaCards;
using AIWriter.Application.Export.Interfaces;
using AIWriter.Domain.Bots;

namespace AIWriter.Infrastructure.Export;

public sealed class JsonBotExporter : IBotExporter
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = true
    };

    public ExportFormat Format => ExportFormat.Json;

    public string FileExtension => ".json";

    public string Export(PreparedBot preparedBot)
    {
        CharaCardV2 charaCardV2 = BotProfileCharaCardV2Mapper.ToCharaCardV2(preparedBot.BotProfile);
        string exportedContent = JsonSerializer.Serialize(charaCardV2, SerializerOptions);

        return exportedContent;
    }
}