using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ManikantPortFolio.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<Content> Items => Set<Content>();
    public DbSet<Revision> Revisions => Set<Revision>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<Job> Jobs => Set<Job>();
    public DbSet<Daily> Counts => Set<Daily>();
    public DbSet<Audit> Audits => Set<Audit>();
    public DbSet<Asset> Assets => Set<Asset>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        Configurations.Schema.Configure(b);
    }
}
