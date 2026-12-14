using Microsoft.AspNetCore.Mvc;

namespace ManikantPortFolio.Controllers;

public class ProjectController(IProjectService projects, ISiteService site) : Controller
{
    [HttpGet("/projects/{slug}")]
    public async Task<IActionResult> Details(string slug)
    {
        var model = await projects.DetailAsync(slug);
        if (model != null)
        {
            ViewData["Analytics"] = (await site.Home()).Features.Analytics;
            return View(model);
        }
        Response.StatusCode = 404;
        return View("Missing");
    }
}
