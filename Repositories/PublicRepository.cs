namespace ManikantPortFolio.Repositories;

public class PublicRepository(ApplicationDbContext db) : IPublicRepository
{
    private Task<List<Content>>? cache;

    public Task<List<Content>> Published() =>
        cache ??= db.Items.AsNoTracking().Where(c => c.Published != null).ToListAsync();

    public async Task<bool> Ready() =>
        await db.Database.CanConnectAsync()
        && await db.Items.AnyAsync(c => c.Kind == "profile" && c.Published != null);
}
