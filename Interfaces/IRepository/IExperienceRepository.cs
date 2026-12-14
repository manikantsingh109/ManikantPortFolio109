namespace ManikantPortFolio.Interfaces;

public interface IExperienceRepository : IGenericRepository<Content>
{
    Task<List<Content>> PublishedAsync();
}
