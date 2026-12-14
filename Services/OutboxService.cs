namespace ManikantPortFolio.Services;

public class OutboxService(IOutboxRepository repo, ISiteService site, IEmailService sender)
    : IOutboxService
{
    public async Task Tick(CancellationToken token)
    {
        var now = DateTimeOffset.UtcNow;
        await repo.Purge(now, token);
        if (!(await site.Home()).Features.Email)
            return;
        var jobs = await repo.Due(now, token);
        foreach (var job in jobs)
        {
            job.Attempts++;
            job.NextAttemptUtc = now.AddMinutes(5);
            job.State = "Sending";
            await repo.Save(token);
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
                timeout.CancelAfter(TimeSpan.FromSeconds(15));
                await sender.Send(timeout.Token);
                job.State = "Sent";
                job.LastErrorCode = null;
            }
            catch
            {
                job.State = job.Attempts >= 4 ? "Failed" : "Pending";
                job.LastErrorCode = "DeliveryError";
                job.NextAttemptUtc = now.AddMinutes(job.Attempts * 2);
            }
            await repo.Save(token);
        }
    }
}
