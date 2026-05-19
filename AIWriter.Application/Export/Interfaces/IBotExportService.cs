using AIWriter.Domain.Bots;

namespace AIWriter.Application.Export.Interfaces;

public interface IBotExportService
{
    string Export(PreparedBot preparedBot, ExportFormat exportFormat);
}
