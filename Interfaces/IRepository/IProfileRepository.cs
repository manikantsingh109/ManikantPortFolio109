namespace ManikantPortFolio.Interfaces;

public interface IProfileRepository : IGenericRepository<Content>
{
    Task<List<Content>> PublishedAsync();
}
