namespace ManikantPortFolio.Interfaces;

public interface IAdminRepository : IGenericRepository<Content>
{
    Task<Dashboard> Dashboard();
    Task<Analytics> Report(int days);
    Task<Content?> Load(string resource, Guid? id);
    Task<Content?> Revision(Guid id);
    Task<Page<Content>> Entries(string resource, int page, int size);
    Task<Page<InboxItem>> Inbox(string? status, int page, int size);
    Task<Page<AssetItem>> Assets(int page, int size);
    Task<bool> Approved(Guid id, bool pdf);
    Task<bool> Active(Guid id);
    void Record(Revision revision);
    void Audit(string actor, string operation, Guid id);
    Task<Guid?> Resume();
    Task<bool> Linked(Guid id);
    Task<bool> Count(string route, int limit);
}
