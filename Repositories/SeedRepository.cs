namespace ManikantPortFolio.Repositories;

public interface ISeedRepository
{
    Task Seed(string file);
}

public class SeedRepository(ApplicationDbContext db) : ISeedRepository
{
    public async Task Seed(string file)
    {
        var root = JsonNode.Parse(await File.ReadAllTextAsync(file))!.AsObject();
        var keys = await db.Items.Select(x => x.SeedKey).ToListAsync();
        void Add(string kind, JsonObject o, int i)
        {
            var key = kind + ":" + i;
            if (keys.Contains(key))
                return;
            o["displayOrder"] = i;
            var c = new Content
            {
                Kind = kind,
                SeedKey = key,
                Draft = o.ToJsonString(),
                Slug = o["slug"]?.ToString(),
            };
            c.Record("Published", "seed");
            db.Items.Add(c);
        }
        Add("profile", root["profile"]!.AsObject(), 0);
        Add(
            "settings",
            new()
            {
                ["ai"] = false,
                ["analytics"] = false,
                ["email"] = false,
                ["motion"] = false,
            },
            0
        );
        foreach (var kind in new[] { "projects", "skills", "experience" })
        {
            int i = 0;
            foreach (var node in root[kind]!.AsArray())
            {
                var j = node!.AsObject();
                if (kind == "experience")
                {
                    j["startMonth"] = new[] { "2026-08", "2023-03", "2022-08" }[i];
                    j["endMonth"] = new string?[] { null, "2026-07", "2023-02" }[i];
                }
                if (kind == "projects")
                {
                    j["nameApproved"] = false;
                    j["clientTitle"] = new[]
                    {
                        "UP AYUSH Portal",
                        "RML Hospital Management",
                        "Prerna and Madhyamik Shiksha",
                        "",
                        "",
                        "",
                    }[i];
                }
                Add(kind, j, i++);
            }
        }
        int k = 0;
        foreach (
            var m in new[]
            {
                ("40%", "Lower reporting latency", "Practitioner registration"),
                ("100,000+", "Schools", "Education reporting"),
                ("Approximately 3 million", "Active students", "Digital learning"),
                ("10,000+", "Concurrent users", "Across education systems"),
            }
        )
            Add(
                "metrics",
                new()
                {
                    ["value"] = m.Item1,
                    ["label"] = m.Item2,
                    ["context"] = m.Item3,
                    ["approved"] = false,
                },
                k++
            );
        await db.SaveChangesAsync();
        Console.WriteLine($"Content rows: {await db.Items.CountAsync()}");
    }
}
