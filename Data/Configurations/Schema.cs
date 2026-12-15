namespace ManikantPortFolio.Data.Configurations;

public static class Schema
{
    public static void Configure(ModelBuilder b)
    {
        b.Entity<OwnerAccount>().HasIndex(x => x.UserName).IsUnique();
        var c = b.Entity<Content>();
        c.HasIndex(x => x.Slug).IsUnique();
        c.HasIndex(x => x.SeedKey).IsUnique();
        c.HasOne<Content>().WithMany().HasForeignKey(x => x.ProjectId);
        foreach (var key in new[] { "PortraitId", "CvId", "CoverId" })
            c.HasOne<Asset>().WithMany().HasForeignKey(key);
        b.Entity<Message>().HasIndex(x => x.RequestId).IsUnique();
    }
}
