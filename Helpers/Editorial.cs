namespace ManikantPortFolio.Helpers;

public static class Editorial
{
    public static readonly string[] Kinds =
    [
        "profile",
        "projects",
        "experience",
        "skills",
        "metrics",
        "settings",
    ];
    public static readonly string[] Categories = ["Government", "Healthcare", "Education", "AI"];

    public static string Text(this JsonObject j, string key) => j[key]?.ToString() ?? "";

    public static bool Yes(this JsonObject j, string key) => j[key]?.ToString() == "true";

    public static void ApplyStatus(this Content c, string status)
    {
        if (status == "Published")
            c.Published = c.Draft;
        else if (status == "Archived")
        {
            c.Published = null;
            c.Slug = null;
        }
    }

    public static JsonObject? ProjectPublic(string kind, JsonObject j)
    {
        if (kind == "metrics" && !j.Yes("approved"))
            return null;
        if (kind == "projects" && j.Yes("nameApproved") && j.Text("clientTitle") != "")
            j["title"] = j.Text("clientTitle");
        foreach (
            var k in new[]
            {
                "approved",
                "nameApproved",
                "clientTitle",
                "projectId",
                "displayOrder",
                "iconKey",
            }
        )
            j.Remove(k);
        if (kind == "profile")
        {
            if (j["cvId"] != null)
                j["resumeUrl"] = "/api/v1/resume";
            if (j["portraitId"] != null)
                j["portraitUrl"] = "/media/" + j.Text("portraitId");
        }
        if (j["coverId"] != null)
            j["coverUrl"] = "/media/" + j.Text("coverId");
        foreach (var k in new[] { "cvId", "portraitId", "coverId" })
            j.Remove(k);
        return j;
    }
}
