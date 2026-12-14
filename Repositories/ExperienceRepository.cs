namespace ManikantPortFolio.Repositories;

public class ExperienceRepository(ApplicationDbContext db, IPublicRepository source)
    : GenericRepository<Content>(db),
        IExperienceRepository
{
    public async Task<List<Content>> PublishedAsync() =>
        (await source.Published()).Where(c => c.Kind == "experience").ToList();
}
