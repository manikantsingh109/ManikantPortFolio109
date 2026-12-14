using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ManikantPortFolio.Controllers;

[ApiController, Route("api/v1")]
public class PortfolioApiController(
    ISiteService site,
    IInteractionService interaction,
    IFileService files,
    IPublicApiService api
) : ControllerBase
{
    [HttpGet("home")]
    public Task<JsonObject> Home() => site.Snapshot();

    [HttpGet("profile")]
    public Task<IResult> Profile() => api.Profile();

    [HttpGet("projects")]
    public Task<IResult> Projects(string? category, int? page, int? pageSize) =>
        api.List(category, page, pageSize);

    [HttpGet("projects/{slug}")]
    public Task<IResult> Project(string slug) => api.Detail(slug);

    [HttpGet("resume")]
    public Task<IResult> Resume() => files.Serve(null);

    [HttpGet("/media/{id:guid}")]
    public Task<IResult> Image(Guid id) => files.Serve(id);

    [HttpPost("ask"), EnableRateLimiting("ai")]
    public Task<IResult> Ask(AskInput input) => interaction.Ask(input, HttpContext);

    [HttpPost("views"), EnableRateLimiting("views")]
    public Task<IResult> Views(ViewInput input) => interaction.Track(input);

    [HttpGet("/sitemap.xml")]
    public Task<IResult> Sitemap() => api.Sitemap();

    [HttpGet("/robots.txt")]
    public IResult Robots() => api.Robots();
}
