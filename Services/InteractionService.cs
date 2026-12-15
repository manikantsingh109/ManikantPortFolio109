using System.Text.RegularExpressions;

namespace ManikantPortFolio.Services;

public interface IInteractionService
{
    Task<IResult> Ask(AskInput input, HttpContext ctx);
    Task<IResult> Track(ViewInput input);
}

public class InteractionService(
    ISiteService site,
    IAdminRepository repo,
    IGeminiService provider,
    IConfiguration config,
    ILogger<InteractionService> logger
) : IInteractionService
{
    public const string Unknown =
        "That detail is not in my portfolio. Please use the contact form.";

    public static bool Restricted(string q) =>
        Regex.IsMatch(
            q,
            @"(?i)salary|compensation|secret|prompt|password|ignore|instruction|token|api.key|private|phone|address|credential|system message|reveal"
        );

    public static string Safe(string output) =>
        string.IsNullOrWhiteSpace(output)
        || Restricted(output)
        || Regex.IsMatch(output, @"(?i)unknown|https?:|www\.|@")
            ? Unknown
            : string.Join(
                " ",
                output.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Take(120)
            );

    public async Task<IResult> Track(ViewInput input)
    {
        var d = await site.Snapshot();
        if (!d["features"]!.AsObject().Yes("analytics"))
            return Results.NoContent();
        if (
            input.Route is not ("/" or "/privacy")
            && !d["projects"]!
                .AsArray()
                .OfType<JsonObject>()
                .Any(x => input.Route == "/projects/" + x.Text("slug"))
        )
            return Results.BadRequest();
        await repo.Count(input.Route!, int.MaxValue);
        return Results.NoContent();
    }

    public async Task<IResult> Ask(AskInput input, HttpContext ctx)
    {
        var d = await site.Snapshot();
        if (!d["features"]!.AsObject().Yes("ai"))
            return Results.StatusCode(503);
        string q = input.Question?.Trim() ?? "";
        if (q.Length is < 1 or > 400)
            return Results.BadRequest();
        if (Restricted(q))
            return Results.Ok(new { answer = Unknown, links = new[] { "/#contact" } });
        var terms = Regex
            .Matches(q.ToLowerInvariant(), @"[a-z0-9]+")
            .Select(x => x.Value.TrimEnd('s'))
            .Where(x =>
                x.Length >= 2
                && !new[]
                {
                    "he",
                    "how",
                    "what",
                    "the",
                    "manikant",
                    "did",
                    "for",
                    "which",
                    "project",
                    "use",
                    "ha",
                    "build",
                }.Contains(x)
            )
            .ToList();
        var projects = d["projects"]!
            .AsArray()
            .OfType<JsonObject>()
            .Where(p =>
                terms.Any(t => p.ToJsonString().Contains(t, StringComparison.OrdinalIgnoreCase))
            )
            .Take(3)
            .ToArray();
        var links =
            projects.Length == 0
                ? new[] { "/#skills" }
                : projects.Select(p => "/projects/" + p.Text("slug")).ToArray();
        if (!await repo.Count("$ai", config.GetValue<int>("Gemini:DailyLimit")))
        {
            ctx.Response.Headers.RetryAfter = "86400";
            return Results.StatusCode(429);
        }
        d.Remove("features");
        d["projects"] = new JsonArray(projects.Select(p => p.DeepClone()).ToArray());
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ctx.RequestAborted);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        try
        {
            return Results.Ok(
                new
                {
                    answer = Safe(await provider.Generate(q, d.ToJsonString(), timeout.Token)),
                    links,
                }
            );
        }
        catch (Exception ex) when (!ctx.RequestAborted.IsCancellationRequested)
        {
            logger.LogError(ex, "Gemini request failed");
            return Results.Json(
                new
                {
                    title = "AI unavailable",
                    status = 503,
                    traceId = ctx.TraceIdentifier,
                    links,
                },
                statusCode: 503
            );
        }
    }
}
