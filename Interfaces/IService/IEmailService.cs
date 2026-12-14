namespace ManikantPortFolio.Interfaces;

public interface IEmailService
{
    Task Send(CancellationToken token);
}
