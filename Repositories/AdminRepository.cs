namespace ManikantPortFolio.Repositories;

public interface IAdminRepository : IGenericRepository<Content>
{
    Task<Dashboard> Dashboard();
    Task<Content?> Load(string resource, Guid? id);
    Task<Page<Content>> Entries(string resource, int page, int size);
    Task<Page<InboxItem>> Inbox(string? status, int page, int size);
    Task<Page<AssetItem>> Assets(int page, int size);
    Task<bool> Approved(Guid id, bool pdf);
    Task<bool> Active(Guid id);
    Task<Guid?> Resume();
    Task<bool> Linked(Guid id);
}

public class AdminRepository(ApplicationDbContext context)
    : GenericRepository<Content>(context),
        IAdminRepository
{
    public async Task<Dashboard> Dashboard()
    {
        var now = DateTimeOffset.UtcNow;
        return new(
            await Db.Items.CountAsync(x => x.Kind == "projects" && x.Published != null),
            await Db.Messages.CountAsync(x => x.Status == "New" && x.ExpiresUtc > now),
            await Db.Messages.CountAsync(x => x.ExpiresUtc > now)
        );
    }

    public Task<Content?> Load(string resource, Guid? id) =>
        Db.Items.SingleOrDefaultAsync(c => c.Kind == resource && (id == null || c.Id == id));

    static async Task<Page<T>> Read<T>(IQueryable<T> q, int p, int size) =>
        new(await q.Skip((p - 1) * size).Take(size).ToArrayAsync(), await q.CountAsync(), p, size);

    public Task<Page<Content>> Entries(string resource, int page, int size) =>
        Read(
            Db.Items.AsNoTracking().Where(c => c.Kind == resource).OrderBy(c => c.SeedKey),
            page,
            size
        );

    public async Task<Page<InboxItem>> Inbox(string? status, int page, int size)
    {
        var now = DateTimeOffset.UtcNow;
        await Db.Messages.Where(m => m.ExpiresUtc <= now).ExecuteDeleteAsync();
        return await Read(
            Db.Messages.AsNoTracking()
                .Where(m => status == null || status == m.Status)
                .OrderByDescending(m => m.CreatedUtc)
                .Select(m => new InboxItem(
                    m.Id,
                    m.Name,
                    m.Email,
                    m.Subject,
                    m.Body,
                    m.Status,
                    m.CreatedUtc
                )),
            page,
            size
        );
    }

    public Task<Page<AssetItem>> Assets(int page, int size) =>
        Read(
            Db.Assets.AsNoTracking()
                .OrderByDescending(a => a.CreatedUtc)
                .Select(a => new AssetItem(a.Id, a.Mime, a.Alt, a.Approved, a.Bytes)),
            page,
            size
        );

    public Task<bool> Approved(Guid id, bool pdf) =>
        Db.Assets.AnyAsync(a => a.Id == id && a.Approved && (a.Mime == "application/pdf") == pdf);

    public Task<bool> Active(Guid id) =>
        Db.Items.AnyAsync(p => p.Id == id && p.Kind == "projects" && p.Published != null);

    public Task<Guid?> Resume() =>
        Db
            .Items.Where(c => c.Kind == "profile" && c.Published != null)
            .Select(c => c.CvId)
            .SingleOrDefaultAsync();

    public Task<bool> Linked(Guid id) =>
        Db.Items.AnyAsync(c => c.Published != null && (c.PortraitId == id || c.CoverId == id));
}
