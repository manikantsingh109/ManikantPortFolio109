namespace ManikantPortFolio.Repositories;

public interface IContactRepository : IGenericRepository<Message>
{
    Task<Guid> Receive(Message message);
}

public class ContactRepository(ApplicationDbContext db)
    : GenericRepository<Message>(db),
        IContactRepository
{
    public async Task<Guid> Receive(Message m)
    {
        await Db.Messages.Where(x => x.ExpiresUtc <= DateTimeOffset.UtcNow).ExecuteDeleteAsync();
        var query = Db.Messages.Where(x => x.RequestId == m.RequestId).Select(x => x.Id);
        var id = await query.FirstOrDefaultAsync();
        if (id != Guid.Empty)
            return id;
        Db.Messages.Add(m);
        try
        {
            await CommitAsync();
            return m.Id;
        }
        catch (DbUpdateException)
        {
            id = await query.FirstOrDefaultAsync();
            if (id == Guid.Empty)
                throw;
            return id;
        }
    }
}
