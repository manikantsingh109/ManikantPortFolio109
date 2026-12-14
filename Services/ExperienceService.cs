namespace ManikantPortFolio.Services;

public class ExperienceService(IExperienceRepository repository) : IExperienceService
{
    public async Task<ExperienceModel[]> ListAsync() =>
        Projection.Read<ExperienceModel>(await repository.PublishedAsync());
}
