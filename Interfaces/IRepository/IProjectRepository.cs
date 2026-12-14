namespace ManikantPortFolio.Interfaces;

public interface IProjectRepository : IGenericRepository<Content>
{
    Task<List<Content>> PublishedAsync();
}
