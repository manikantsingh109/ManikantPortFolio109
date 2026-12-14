namespace ManikantPortFolio.Interfaces;

public interface IGenericRepository<T>
    where T : Row
{
    ValueTask<T?> FindAsync(Guid id);
    void Add(T item);
    void Remove(T item);
    Task CommitAsync();
}
