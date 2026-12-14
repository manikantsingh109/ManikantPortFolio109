using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace ManikantPortFolio.Helpers;

public static class Rules
{
    public static readonly Dictionary<string, string> Fields = new()
    {
        ["profile"] = "name headline location summary bio education links ?portraitId ?cvId",
        ["projects"] =
            "title slug category problem contribution workflow outcome tags ?clientTitle ?nameApproved ?coverId",
        ["experience"] = "dates role employer summary ?startMonth ?endMonth",
        ["skills"] = "group labels ?iconKey",
        ["metrics"] = "value label context approved ?projectId",
        ["settings"] = "ai email analytics motion",
    };

    public static bool Valid(string kind, JsonObject j)
    {
        if (!Fields.TryGetValue(kind, out var fields))
            return false;
        var keys = fields.Split(' ');
        if (keys.Any(k => !k.StartsWith('?') && !j.ContainsKey(k)))
            return false;
        foreach (var (k, v) in j)
        {
            if (k == "displayOrder")
            {
                if (v is not JsonValue n || !n.TryGetValue<int>(out _))
                    return false;
                continue;
            }
            if (!keys.Contains(k) && !keys.Contains("?" + k))
                return false;
            if (k == "links")
            {
                if (v is not JsonObject links || !links.ContainsKey("linkedin"))
                    return false;
                foreach (var (name, url) in links)
                {
                    if (
                        name is not ("linkedin" or "github")
                        || !Uri.TryCreate(url?.ToString(), UriKind.Absolute, out var u)
                        || u.Scheme != "https"
                        || u.UserInfo != ""
                        || (u.Host.StartsWith("www.") ? u.Host[4..] : u.Host)
                            != (name == "github" ? "github.com" : "linkedin.com")
                        || u.AbsoluteUri.Length > 400
                    )
                        return false;
                }
                continue;
            }
            if (k is "labels" or "tags")
            {
                if (
                    v is not JsonArray a
                    || a.Count is 0 or > 40
                    || a.Any(x =>
                        x is not JsonValue val
                        || !val.TryGetValue<string>(out var t)
                        || string.IsNullOrWhiteSpace(t)
                        || t.Length > 80
                    )
                )
                    return false;
                continue;
            }
            if (k is "approved" or "nameApproved" or "ai" or "email" or "analytics" or "motion")
            {
                if (v is not JsonValue flag || !flag.TryGetValue<bool>(out _))
                    return false;
                continue;
            }
            if (v == null && keys.Contains("?" + k))
                continue;
            if (
                v is not JsonValue value
                || !value.TryGetValue<string>(out var s)
                || s.Length > 2000
                || string.IsNullOrWhiteSpace(s) && !keys.Contains("?" + k)
            )
                return false;
            if (k.EndsWith("Id") && !Guid.TryParse(s, out _))
                return false;
            if (k == "slug" && (s.Length > 90 || !Regex.IsMatch(s, @"^[a-z0-9]+(-[a-z0-9]+)*$")))
                return false;
            if (k == "category" && !Editorial.Categories.Contains(s))
                return false;
            if (k == "iconKey" && s is not ("code" or "database" or "tools"))
                return false;
            if (
                kind != "metrics"
                && Regex.IsMatch(
                    s,
                    @"(?i)40\s*%|100,?000|3\s*million|10,?000|bug.free|zero.latency"
                )
            )
                return false;
        }
        return true;
    }
}
