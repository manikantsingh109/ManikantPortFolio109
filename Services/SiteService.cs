namespace ManikantPortFolio.Services;

public class SiteService(
    IProfileService profile,
    IProjectService project,
    IExperienceService experience,
    ISkillService skills,
    IPublicRepository repository,
    IConfiguration config
) : ISiteService
{
    public Task<bool> Ready() => repository.Ready();

    public async Task<JsonObject> Snapshot() =>
        System
            .Text.Json.JsonSerializer.SerializeToNode(
                await Home(),
                new System.Text.Json.JsonSerializerOptions(
                    System.Text.Json.JsonSerializerDefaults.Web
                )
                {
                    DefaultIgnoreCondition = System
                        .Text
                        .Json
                        .Serialization
                        .JsonIgnoreCondition
                        .WhenWritingNull,
                }
            )!
            .AsObject();

    public async Task<SiteModel> Home()
    {
        var rows = await repository.Published();
        var f = JsonNode
            .Parse(rows.FirstOrDefault(c => c.Kind == "settings")?.Published ?? "{}")!
            .AsObject();
        foreach (var key in new[] { "ai", "analytics", "email", "motion" })
            f[key] = f.Yes(key) && config.GetValue<bool>("Features:" + key);
        f["ai"] =
            f.Yes("ai")
            && Has("Gemini:ApiKey", "Gemini:Model")
            && config.GetValue<int>("Gemini:DailyLimit") > 0;
        f["email"] =
            f.Yes("email")
            && Has("Mail:Host", "Mail:User", "Mail:Password", "Mail:To", "Mail:From");
        f["retention"] = Math.Max(1, config.GetValue("Privacy:RetentionDays", 90));

        return new(
            (await profile.ListAsync()).Single(),
            await project.ListAsync(),
            await experience.ListAsync(),
            await skills.ListAsync(),
            Projection.Read<MetricModel>(
                rows.Where(c =>
                    c.Kind == "metrics"
                    && (c.ProjectId == null || rows.Any(p => p.Id == c.ProjectId))
                )
            ),
            new(
                f.Yes("ai"),
                f.Yes("analytics"),
                f.Yes("email"),
                f.Yes("motion"),
                (int)f["retention"]!
            )
        );
    }

    bool Has(params string[] keys) => keys.All(k => !string.IsNullOrWhiteSpace(config[k]));
}
