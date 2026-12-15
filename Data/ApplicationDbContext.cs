namespace ManikantPortFolio.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<OwnerAccount> Owners => Set<OwnerAccount>();
    public DbSet<Content> Items => Set<Content>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<Asset> Assets => Set<Asset>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        Configurations.Schema.Configure(b);
    }
}
