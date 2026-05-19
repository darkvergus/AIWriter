using AIWriter.Application.BotPreparation;
using AIWriter.Application.BotPreparation.Interfaces;
using AIWriter.Application.Validation;
using AIWriter.Domain.Bots;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace AIWriter.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IValidator<BotProfile>, BotProfileValidator>();
        services.AddScoped<IValidator<CharacterSheet>, CharacterSheetValidator>();
        services.AddScoped<IValidator<Lorebook>, LorebookValidator>();
        services.AddScoped<IValidator<LorebookEntry>, LorebookEntryValidator>();
        services.AddScoped<IValidator<Scenario>, ScenarioValidator>();
        services.AddScoped<IValidator<InitialMessage>, InitialMessageValidator>();
        services.AddScoped<IBotPreparationService, BotPreparationService>();

        return services;
    }
}
