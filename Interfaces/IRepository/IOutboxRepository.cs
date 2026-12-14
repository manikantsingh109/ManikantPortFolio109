namespace ManikantPortFolio.Interfaces;

public interface IOutboxRepository
{
    Task Purge(DateTimeOffset now, CancellationToken token);
    Task<List<Job>> Due(DateTimeOffset now, CancellationToken token);
    Task Save(CancellationToken token);
}
