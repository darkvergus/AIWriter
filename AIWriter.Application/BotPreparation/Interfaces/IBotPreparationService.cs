using AIWriter.Domain.Bots;

namespace AIWriter.Application.BotPreparation.Interfaces;

public interface IBotPreparationService
{
    Task<PrepareBotResult> PrepareAsync(BotProfile botProfile, CancellationToken cancellationToken = default);
}
