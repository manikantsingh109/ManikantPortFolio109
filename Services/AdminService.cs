namespace ManikantPortFolio.Services;

public interface IAdminService
{
    Task<WorkspaceModel?> Workspace(
        string section,
        int page,
        string? status,
        int size = 20
    );
    Task<IResult> Read(string resource, Guid? id, int page, int size, string? status);
    Task<IResult> Write(string resource, Guid? id, JsonObject draft, bool create);
    Task<IResult> Status(string resource, Guid id, string operation);
    Task<IResult> Message(Guid id, string? status, bool delete);
}

public class AdminService(
    IAdminRepository repo,
    IContactRepository contacts,
    ILogger<AdminService> logger,
    IHttpContextAccessor accessor
) : IAdminService
{
    HttpContext Context => accessor.HttpContext!;

    bool Matches(Row c) =>
        Context.Request.Headers.IfMatch.ToString().Trim('"') == Convert.ToBase64String(c.Version);

    static EditorItem Dto(Content c) =>
        new(
            c.Id,
            c.Kind,
            Convert.ToBase64String(c.Version),
            JsonNode.Parse(c.Draft)!.AsObject(),
            c.Published != null
        );

    async Task<IResult> Save(Content c, JsonObject j, string status)
    {
        if (status != "Archived" && !Rules.Valid(c.Kind, j))
            return Results.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    {
                        "draft",
                        ["Invalid content. Check required fields, links and metric restrictions."]
                    },
                }
            );
        if (status == "Published")
        {
            if (c.Kind == "projects")
                c.Slug = j.Text("slug");
            async Task<Guid?> AssetId(string key, bool pdf)
            {
                if (j[key] == null)
                    return null;
                var id = Guid.Parse(j.Text(key));
                if (!await repo.Approved(id, pdf))
                    throw new InvalidDataException();
                return id;
            }
            try
            {
                c.CvId = await AssetId("cvId", true);
                c.PortraitId = await AssetId("portraitId", false);
                c.CoverId = await AssetId("coverId", false);
            }
            catch (InvalidDataException)
            {
                return Results.BadRequest();
            }
            if (c.Kind == "metrics")
            {
                c.ProjectId = j["projectId"] == null ? null : Guid.Parse(j.Text("projectId"));
                if (c.ProjectId != null && !await repo.Active(c.ProjectId.Value))
                    return Results.BadRequest();
            }
        }
        c.Draft = j.ToJsonString();
        c.ApplyStatus(status);
        try
        {
            await repo.CommitAsync();
            return Results.Ok(Dto(c));
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.StatusCode(412);
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Content update failed");
            return Results.Conflict();
        }
    }

    public async Task<WorkspaceModel?> Workspace(
        string section,
        int page,
        string? status,
        int size = 20
    )
    {
        if (page is < 1 or > 1000000 || size is < 1 or > 50)
            return null;
        switch (section)
        {
            case "dashboard":
                return new(section, Stats: await repo.Dashboard());
            case "password":
                return new(section);
            case "messages":
                var inbox = await repo.Inbox(status, page, size);
                return new(
                    section,
                    Messages: inbox.Items,
                    Page: page,
                    Total: inbox.Total,
                    Status: status
                );
            case "assets":
                var assets = await repo.Assets(page, size);
                return new(section, Assets: assets.Items, Page: page, Total: assets.Total);
            default:
                if (!Editorial.Kinds.Contains(section))
                    return null;
                var list = await repo.Entries(section, page, size);
                return new(
                    section,
                    Entries: list.Items.Select(Dto).ToArray(),
                    Page: page,
                    Total: list.Total
                );
        }
    }

    public async Task<IResult> Read(
        string resource,
        Guid? id,
        int page,
        int size,
        string? status
    )
    {
        if (id != null || resource is "profile" or "settings")
        {
            if (!Editorial.Kinds.Contains(resource))
                return Results.NotFound();
            var c = await repo.Load(resource, id);
            return c == null ? Results.NotFound() : Results.Ok(Dto(c));
        }
        var model = await Workspace(resource, page, status, size);
        if (model == null)
            return
                Editorial.Kinds.Contains(resource) || resource is "messages" or "assets"
                ? Results.BadRequest()
                : Results.NotFound();
        if (model.Stats != null)
            return Results.Ok(model.Stats);
        return Results.Ok(
            new
            {
                items = (object?)model.Entries ?? (object?)model.Messages ?? model.Assets,
                page,
                pageSize = size,
                model.Total,
            }
        );
    }

    public async Task<IResult> Write(string resource, Guid? id, JsonObject draft, bool create)
    {
        if (!Editorial.Kinds.Contains(resource))
            return Results.NotFound();
        if (create)
        {
            if (resource is "profile" or "settings")
                return Results.BadRequest();
            var item = new Content { Kind = resource, SeedKey = Guid.NewGuid().ToString() };
            repo.Add(item);
            return await Save(item, draft, "Draft");
        }
        if (id == null && resource is not ("profile" or "settings"))
            return Results.NotFound();
        var c = await repo.Load(resource, id);
        if (c == null)
            return Results.NotFound();
        if (!Matches(c))
            return Results.StatusCode(412);
        return await Save(c, draft, resource == "settings" ? "Published" : "Draft");
    }

    public async Task<IResult> Status(string resource, Guid id, string operation)
    {
        if (!Editorial.Kinds.Contains(resource) || operation is not ("publish" or "archive"))
            return Results.NotFound();
        var c = await repo.Load(resource, id);
        if (c == null)
            return Results.NotFound();
        if (!Matches(c))
            return Results.StatusCode(412);
        if (operation == "archive" && c.Kind is "profile" or "settings")
            return Results.BadRequest();
        return await Save(
            c,
            JsonNode.Parse(c.Draft)!.AsObject(),
            operation == "publish" ? "Published" : "Archived"
        );
    }

    public async Task<IResult> Message(Guid id, string? status, bool delete)
    {
        if (!delete && status is not ("New" or "Archived" or "Read"))
            return Results.BadRequest();
        var m = await contacts.FindAsync(id);
        if (m == null)
            return Results.NotFound();
        if (delete)
            contacts.Remove(m);
        else
            m.Status = status!;
        await contacts.CommitAsync();
        return Results.NoContent();
    }
}
