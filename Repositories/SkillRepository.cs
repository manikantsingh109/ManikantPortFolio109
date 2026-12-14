namespace ManikantPortFolio.Repositories;

public class SkillRepository(ApplicationDbContext db, IPublicRepository source)
    : GenericRepository<Content>(db),
        ISkillRepository
{
    public async Task<List<Content>> PublishedAsync() =>
        (await source.Published()).Where(c => c.Kind == "skills").ToList();
}
