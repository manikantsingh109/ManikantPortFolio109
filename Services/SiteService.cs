namespace ManikantPortFolio.Services;

public interface ISiteService
{
    Task<SiteModel> Home();
    Task<DetailModel?> ProjectDetailAsync(string slug);
    Task<bool> Ready();
    Task<JsonObject> Snapshot();
}

public sealed class ProfileUnavailableException : Exception { }

public class SiteService(
    IPublicRepository repository,
    IConfiguration config
) : ISiteService
{
    public Task<bool> Ready() => repository.Ready();

    public async Task<DetailModel?> ProjectDetailAsync(string slug)
    {
        var all = Projection.Read<ProjectModel>(
            (await repository.Published()).Where(c => c.Kind == "projects")
        );
        int i = Array.FindIndex(all, p => p.Slug == slug);
        return i < 0 ? null : new(all[i], all.Length > 1 ? all[(i + 1) % all.Length] : null);
    }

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

        T[] ReadKind<T>(string kind) => Projection.Read<T>(rows.Where(c => c.Kind == kind));

        var profiles = ReadKind<ProfileModel>("profile");
        if (profiles.Length != 1)
            throw new ProfileUnavailableException();
        return new(
            profiles[0],
            ReadKind<ProjectModel>("projects"),
            ReadKind<ExperienceModel>("experience"),
            ReadKind<SkillModel>("skills"),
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
