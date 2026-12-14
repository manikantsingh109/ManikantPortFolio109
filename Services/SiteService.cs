namespace ManikantPortFolio.Services;

public sealed class ProfileUnavailableException : Exception { }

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
            && int.TryParse(config["Gemini:DailyLimit"], out var limit) && limit > 0;
        f["email"] = f.Yes("email") && EmailConfigured(config);
        f["retention"] = Math.Max(1, config.GetValue("Privacy:RetentionDays", 90));

        var profiles = await profile.ListAsync();
        if (profiles.Length != 1)
            throw new ProfileUnavailableException();
        return new(
            profiles[0],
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

    internal static bool EmailConfigured(IConfiguration config) =>
        config.GetValue<bool>("Features:Email")
        && new[] { "Host", "User", "Password", "From", "To" }
            .All(key => !string.IsNullOrWhiteSpace(config["Mail:" + key]))
        && (config["Mail:Port"] == null || int.TryParse(config["Mail:Port"], out var port) && port is > 0 and <= 65535);

    bool Has(params string[] keys) => keys.All(k => !string.IsNullOrWhiteSpace(config[k]));
}
