namespace ManikantPortFolio.Interfaces;

public interface IPublicRepository
{
    Task<List<Content>> Published();
    Task<bool> Ready();
}
