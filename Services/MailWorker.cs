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
                using var scope = factory.CreateScope();
                await scope.ServiceProvider.GetRequiredService<IOutboxService>().Tick(token);
            }
            catch (Exception e) when (!token.IsCancellationRequested)
            {
                logger.LogWarning("Inbox maintenance failed with {Type}", e.GetType().Name);
            }
            await Task.Delay(TimeSpan.FromMinutes(1), token);
        }
    }
}
