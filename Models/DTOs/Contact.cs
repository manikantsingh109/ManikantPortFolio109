using System.Net.Mail;
using System.Text.RegularExpressions;

namespace ManikantPortFolio.Models.DTOs;

public record Contact(Guid RequestId, string? Name, string? Email, string? Subject, string? Body)
{
    public Message? Parse(int days, bool mail)
    {
        string n = Name?.Trim() ?? "",
            e = Email?.Trim() ?? "",
            s = Subject?.Trim() ?? "",
            b = Body?.Trim() ?? "";
        if (
            RequestId == Guid.Empty
            || n.Length is < 2 or > 80
            || s.Length is < 3 or > 120
            || b.Length is < 10 or > 2000
            || e.Length > 254
            || Regex.IsMatch(Name + Email + Subject, @"[\r\n]")
            || !MailAddress.TryCreate(e, out var address)
            || address.Address != e
            || !address.Host.Contains('.')
        )
            return null;
        return new()
        {
            Name = n,
            Email = e,
            Subject = s,
            Body = b,
            RequestId = RequestId,
            ExpiresUtc = DateTimeOffset.UtcNow.AddDays(days),
            Notification = new() { State = mail ? "Pending" : "Off" },
        };
    }
}
