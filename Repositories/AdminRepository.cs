namespace ManikantPortFolio.Repositories;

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

public class AdminRepository(ApplicationDbContext context)
    : GenericRepository<Content>(context),
        IAdminRepository
{
    public async Task<Dashboard> Dashboard() =>
        new(
            await Db.Items.CountAsync(x => x.Kind == "projects" && x.Published != null),
            await Db.Messages.CountAsync(x =>
                x.Status == "New" && x.ExpiresUtc > DateTimeOffset.UtcNow
            ),
            await Db.Counts.Where(x => x.Route != "$ai").SumAsync(x => x.Count)
        );

    public async Task<Analytics> Report(int days)
    {
        var since = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(1 - days), TimeSpan.Zero);
        var date = DateOnly.FromDateTime(since.UtcDateTime);
        return new(
            await Db.Messages.CountAsync(m => m.CreatedUtc >= since),
            await Db
                .Counts.AsNoTracking()
                .Where(c => c.Day >= date && c.Route != "$ai")
                .OrderByDescending(c => c.Day)
                .Select(c => new ViewCount(c.Day, c.Route, c.Count))
                .ToArrayAsync()
        );
    }

    public Task<Content?> Load(string resource, Guid? id) =>
        Db
            .Items.Include(c => c.History)
            .SingleOrDefaultAsync(c => c.Kind == resource && (id == null || c.Id == id));

    public Task<Content?> Revision(Guid id) =>
        Db.Items.Include(c => c.History).SingleOrDefaultAsync(c => c.History.Any(r => r.Id == id));

    static async Task<Page<T>> Read<T>(IQueryable<T> q, int p, int size) =>
        new(await q.Skip((p - 1) * size).Take(size).ToArrayAsync(), await q.CountAsync(), p, size);

    public Task<Page<Content>> Entries(string resource, int page, int size) =>
        Read(
            Db.Items.AsNoTracking()
                .Where(c => c.Kind == resource)
                .Include(c => c.History)
                .OrderBy(c => c.SeedKey),
            page,
            size
        );

    public Task<Page<InboxItem>> Inbox(string? status, int page, int size) =>
        Read(
            Db.Messages.AsNoTracking()
                .Where(m =>
                    m.ExpiresUtc > DateTimeOffset.UtcNow && (status == null || status == m.Status)
                )
                .OrderByDescending(m => m.CreatedUtc)
                .Select(m => new InboxItem(
                    m.Id,
                    m.Name,
                    m.Email,
                    m.Subject,
                    m.Body,
                    m.Status,
                    m.CreatedUtc,
                    new NotificationItem(m.Notification.State, m.Notification.LastErrorCode)
                )),
            page,
            size
        );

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

    public void Record(Revision revision) => Db.Revisions.Add(revision);

    public void Audit(string actor, string operation, Guid id) =>
        Db.Audits.Add(
            new()
            {
                Actor = actor,
                Operation = operation,
                EntityId = id,
            }
        );

    public Task<Guid?> Resume() =>
        Db
            .Items.Where(c => c.Kind == "profile" && c.Published != null)
            .Select(c => c.CvId)
            .SingleOrDefaultAsync();

    public Task<bool> Linked(Guid id) =>
        Db.Items.AnyAsync(c => c.Published != null && (c.PortraitId == id || c.CoverId == id));

    public async Task<bool> Count(string route, int limit)
    {
        var day = DateOnly.FromDateTime(DateTime.UtcNow);
        var count = await Db.Database.ExecuteSqlInterpolatedAsync(
            $@"MERGE [Counts] WITH (HOLDLOCK) AS t
 USING (SELECT {route} AS [Route],{day} AS [Day]) AS s ON s.[Day]=t.[Day] AND s.[Route]=t.[Route]
 WHEN MATCHED AND t.[Count]<{limit} THEN UPDATE SET [Count]=[Count]+1
 WHEN NOT MATCHED THEN INSERT ([Id],[CreatedUtc],[Route],[Day],[Count]) VALUES(NEWID(),SYSDATETIMEOFFSET(),s.[Route],s.[Day],1);"
        );
        return count > 0;
    }
}
