using AIWriter.Application.Characters.Interfaces;
using AIWriter.Application.Export;
using AIWriter.Application.Export.Interfaces;
using AIWriter.Infrastructure.Characters;
using AIWriter.Infrastructure.Export;
using Microsoft.Extensions.DependencyInjection;

namespace AIWriter.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
    {
        services.AddScoped<IBotExporter, JsonBotExporter>();
        services.AddScoped<IBotExporter, MarkdownBotExporter>();
        services.AddScoped<IBotExportService, BotExportService>();
        services.AddSingleton<ICharacterLibraryPathProvider, LocalApplicationDataCharacterLibraryPathProvider>();
        services.AddScoped<ICharacterLibraryService, LocalCharacterLibraryService>();

        return services;
    }
}
