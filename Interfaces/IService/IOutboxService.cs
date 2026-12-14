namespace ManikantPortFolio.Interfaces;

public interface IOutboxService
{
    Task Tick(CancellationToken token);
}
