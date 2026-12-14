namespace ManikantPortFolio.Services;

public class SkillService(ISkillRepository repository) : ISkillService
{
    public async Task<SkillModel[]> ListAsync() =>
        Projection.Read<SkillModel>(await repository.PublishedAsync());
}
