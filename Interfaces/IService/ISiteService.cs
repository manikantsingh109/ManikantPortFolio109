namespace ManikantPortFolio.Interfaces;

public interface ISiteService
{
    Task<SiteModel> Home();
    Task<bool> Ready();
    Task<JsonObject> Snapshot();
}
