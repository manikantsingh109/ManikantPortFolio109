namespace ManikantPortFolio.Repositories;

public class ProfileRepository(ApplicationDbContext db, IPublicRepository source)
    : GenericRepository<Content>(db),
        IProfileRepository
{
    public async Task<List<Content>> PublishedAsync() =>
        (await source.Published()).Where(c => c.Kind == "profile").ToList();
}
