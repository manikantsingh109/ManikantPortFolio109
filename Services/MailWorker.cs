namespace ManikantPortFolio.Services;

public class MailWorker(IServiceScopeFactory factory, ILogger<MailWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                await using var scope = factory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IOutboxService>().Tick(token);
            }
            catch (Exception e) when (!token.IsCancellationRequested)
            {
                logger.LogError(e, "Inbox maintenance failed");
            }
            await Task.Delay(TimeSpan.FromMinutes(1), token);
        }
    }
}
