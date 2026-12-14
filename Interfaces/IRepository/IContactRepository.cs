namespace ManikantPortFolio.Interfaces;

public interface IContactRepository : IGenericRepository<Message>
{
    Task<Guid> Receive(Message message);
}
