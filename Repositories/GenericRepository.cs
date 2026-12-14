namespace ManikantPortFolio.Repositories;

public class GenericRepository<T>(ApplicationDbContext context) : IGenericRepository<T>
    where T : Row
{
    protected ApplicationDbContext Db => context;

    public ValueTask<T?> FindAsync(Guid id) => Db.Set<T>().FindAsync(id);

    public void Add(T item) => Db.Set<T>().Add(item);

    public void Remove(T item) => Db.Set<T>().Remove(item);

    public Task CommitAsync() => Db.SaveChangesAsync();
}
