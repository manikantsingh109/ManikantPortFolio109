namespace ManikantPortFolio.Repositories;

public interface IOutboxRepository
{
    Task Purge(DateTimeOffset now, CancellationToken token);
    Task<List<Job>> Due(DateTimeOffset now, CancellationToken token);
    Task Save(CancellationToken token);
}

public class OutboxRepository(ApplicationDbContext db) : IOutboxRepository
{
    public Task Purge(DateTimeOffset now, CancellationToken token) =>
        db.Messages.Where(m => m.ExpiresUtc <= now).ExecuteDeleteAsync(token);

    public Task<List<Job>> Due(DateTimeOffset now, CancellationToken token) =>
        db
            .Jobs.Where(j =>
                (j.State == "Pending" || j.State == "Sending") && j.NextAttemptUtc <= now
            )
            .OrderBy(j => j.NextAttemptUtc)
            .Take(10)
            .ToListAsync(token);

    public Task Save(CancellationToken token) => db.SaveChangesAsync(token);
}
