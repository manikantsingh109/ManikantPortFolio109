namespace ManikantPortFolio.Services;

public interface IPublicApiService
{
    Task<IResult> Profile();
    Task<IResult> List(string? category, int? page, int? pageSize);
    Task<IResult> Detail(string slug);
    Task<IResult> Sitemap();
    IResult Robots();
}

public class PublicApiService(ISiteService site, IConfiguration config) : IPublicApiService
{
    public static IResult Page<T>(IEnumerable<T> all, int? page, int? pageSize)
    {
        int p = page ?? 1,
            s = pageSize ?? 20;
        if (p < 1 || p > 1000000 || s is < 1 or > 50)
            return Results.BadRequest();
        return Results.Ok(
            new
            {
                items = all.Skip((p - 1) * s).Take(s),
                page = p,
                pageSize = s,
                total = all.Count(),
            }
        );
    }

    public async Task<IResult> Profile()
    {
        var p = (await site.Snapshot())["profile"]?.AsObject();
        if (p == null)
            return Results.NotFound();
        p.Remove("bio");
        p.Remove("education");
        return Results.Ok(p);
    }

    public async Task<IResult> List(string? category, int? page, int? pageSize)
    {
        if (
            category != null
            && !Editorial.Categories.Contains(category, StringComparer.OrdinalIgnoreCase)
        )
            return Results.BadRequest();
        var list = (await site.Snapshot())["projects"]!
            .AsArray()
            .OfType<JsonObject>()
            .Where(p =>
                category == null
                || p.Text("category").Equals(category, StringComparison.OrdinalIgnoreCase)
            )
            .ToList();
        foreach (var p in list)
        foreach (var k in new[] { "workflow", "problem", "outcome" })
            p.Remove(k);
        return Page(list, page, pageSize);
    }

    public async Task<IResult> Detail(string slug) =>
        (await site.Snapshot())["projects"]!
            .AsArray()
            .OfType<JsonObject>()
            .FirstOrDefault(p => p.Text("slug") == slug)
            is { } project
            ? Results.Ok(project)
            : Results.NotFound();

    string Origin => config["Site:BaseUrl"]!.TrimEnd('/');

    public IResult Robots() =>
        Results.Text(
            $"User-agent: *\nDisallow: /admin\nDisallow: /api/\nSitemap: {Origin}/sitemap.xml"
        );

    public async Task<IResult> Sitemap()
    {
        var paths = new[] { "/", "/privacy" }.Concat(
            (await site.Home()).Projects.Select(p => "/projects/" + p.Slug)
        );
        return Results.Text(
            "<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">"
                + string.Concat(
                    paths.Select(p =>
                        "<url><loc>" + System.Net.WebUtility.HtmlEncode(Origin + p) + "</loc></url>"
                    )
                )
                + "</urlset>",
            "application/xml"
        );
    }
}
