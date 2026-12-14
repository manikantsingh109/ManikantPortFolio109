namespace ManikantPortFolio.Services;

public class ProjectService(IProjectRepository repository) : IProjectService
{
    public async Task<ProjectModel[]> ListAsync() =>
        Projection.Read<ProjectModel>(await repository.PublishedAsync());

    public async Task<DetailModel?> DetailAsync(string slug)
    {
        var all = await ListAsync();
        int i = Array.FindIndex(all, p => p.Slug == slug);
        return i < 0 ? null : new(all[i], all.Length > 1 ? all[(i + 1) % all.Length] : null);
    }
}
