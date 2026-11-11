namespace Sendify.Bot;

/// <summary>
/// Keeps the bot process alive. Telegram behaviour is added in a later phase.
/// </summary>
public sealed class BotWorker : BackgroundService
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The host is shutting down.
        }
    }
}
