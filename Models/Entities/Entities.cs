using System.ComponentModel.DataAnnotations;
using System.Net.Mail;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace ManikantPortFolio.Models.Entities;

public abstract class Row
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;

    [Timestamp]
    public byte[] Version { get; set; } = [];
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
    public Guid Latest { get; set; }
    public List<Revision> History { get; set; } = [];
}

public class Revision : Row
{
    public Guid ContentId { get; set; }
    public required string Snapshot { get; set; }

    [MaxLength(20)]
    public required string Status { get; set; }

    [MaxLength(64)]
    public string AuthorId { get; set; } = "seed";
    public DateTimeOffset? PublishedUtc { get; set; }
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

public class Audit : Row
{
    [MaxLength(64)]
    public required string Actor { get; set; }

    [MaxLength(40)]
    public required string Operation { get; set; }
    public Guid EntityId { get; set; }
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
    public Job Notification { get; set; } = new();
}

public class Job : Row
{
    public Guid MessageId { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset NextAttemptUtc { get; set; } = DateTimeOffset.UtcNow;

    [MaxLength(20)]
    public string State { get; set; } = "Off";

    [MaxLength(40)]
    public string? LastErrorCode { get; set; }
}

public class Daily : Row
{
    public DateOnly Day { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);

    [MaxLength(120)]
    public required string Route { get; set; }
    public int Count { get; set; }
}
