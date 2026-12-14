namespace ManikantPortFolio.Repositories;

public class ProjectRepository(ApplicationDbContext db, IPublicRepository source)
    : GenericRepository<Content>(db),
        IProjectRepository
{
    public async Task<List<Content>> PublishedAsync() =>
        (await source.Published()).Where(c => c.Kind == "projects").ToList();
}
