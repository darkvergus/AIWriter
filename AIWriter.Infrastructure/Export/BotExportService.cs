using AIWriter.Application.Export;
using AIWriter.Application.Export.Interfaces;
using AIWriter.Domain.Bots;

namespace AIWriter.Infrastructure.Export;

public sealed class BotExportService(IEnumerable<IBotExporter> botExporters) : IBotExportService
{
    private readonly IReadOnlyList<IBotExporter> botExporters = [.. botExporters];

    public string Export(PreparedBot preparedBot, ExportFormat exportFormat)
    {
        IBotExporter? botExporter = botExporters.FirstOrDefault(candidateExporter => candidateExporter.Format == exportFormat);

        return botExporter is null ? throw new InvalidOperationException($"No bot exporter registered for {exportFormat}.") : botExporter.Export(preparedBot);
    }
}
