using System.ComponentModel.DataAnnotations;

namespace ManikantPortFolio.Models.Entities;

public abstract class Row
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;

    [Timestamp]
    public byte[] Version { get; set; } = [];
}

public class OwnerAccount : Row
{
    [MaxLength(64)]
    public required string UserName { get; set; }

    [MaxLength(512)]
    public required string PasswordHash { get; set; }

    [MaxLength(64)]
    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");

    [MaxLength(64)]
    public string AuthenticatorKey { get; set; } = "";

    public bool TwoFactorEnabled { get; set; }
    public int AccessFailedCount { get; set; }
    public DateTimeOffset? LockoutEndUtc { get; set; }
}

public class Content : Row
{
    [MaxLength(20)]
    public required string Kind { get; set; }

    [MaxLength(120)]
    public required string SeedKey { get; set; }

    [MaxLength(90)]
    public string? Slug { get; set; }
    public Guid? ProjectId { get; set; }
    public Guid? PortraitId { get; set; }
    public Guid? CvId { get; set; }
    public Guid? CoverId { get; set; }
    public string? Published { get; set; }
    public string Draft { get; set; } = "{}";
}

public class Asset : Row
{
    [MaxLength(80)]
    public required string Mime { get; set; }

    [MaxLength(250)]
    public required string Alt { get; set; }
    public bool Approved { get; set; }
    public long Bytes { get; set; }
}

public class Message : Row
{
    public Guid RequestId { get; set; }

    [MaxLength(80)]
    public required string Name { get; set; }

    [MaxLength(254)]
    public required string Email { get; set; }

    [MaxLength(120)]
    public required string Subject { get; set; }

    [MaxLength(2000)]
    public required string Body { get; set; }

    [MaxLength(12)]
    public string Status { get; set; } = "New";
    public DateTimeOffset ExpiresUtc { get; set; }
}
