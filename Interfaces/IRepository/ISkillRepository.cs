namespace ManikantPortFolio.Interfaces;

public interface ISkillRepository : IGenericRepository<Content>
{
    Task<List<Content>> PublishedAsync();
}
