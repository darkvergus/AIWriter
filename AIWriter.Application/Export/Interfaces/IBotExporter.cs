using AIWriter.Domain.Bots;

namespace AIWriter.Application.Export.Interfaces;

public interface IBotExporter
{
    ExportFormat Format { get; }

    string FileExtension { get; }

    string Export(PreparedBot preparedBot);
}
