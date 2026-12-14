using System.Diagnostics;
using ManikantPortFolio.Models;
using Microsoft.AspNetCore.Mvc;

namespace ManikantPortFolio.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        private readonly ISiteService _site;

        public HomeController(ILogger<HomeController> logger, ISiteService site)
        {
            _logger = logger;
            _site = site;
        }

        public async Task<IActionResult> Index() => View(await _site.Home());

        [HttpGet("/privacy")]
        [HttpGet("/Home/Privacy")]
        public async Task<IActionResult> Privacy() => View((await _site.Home()).Features);

        [HttpGet("/live")]
        public IActionResult Live() => Ok();

        [HttpGet("/ready")]
        public async Task<IActionResult> Ready()
        {
            try
            {
                if (await _site.Ready())
                    return Ok();
                _logger.LogError("Readiness requires exactly one published profile");
            }
            catch (Exception ex) when (ex.GetBaseException() is System.Data.Common.DbException
                || ex.InnerException is System.Data.Common.DbException || ex is System.Data.Common.DbException)
            {
                _logger.LogError(ex, "Database readiness query failed");
            }
            return StatusCode(503);
        }

        [Route("/{**path}", Order = 9999)]
        public IActionResult Missing(string? path)
        {
            if (
                Request.Path.StartsWithSegments("/api") || Request.Path.StartsWithSegments("/media")
            )
                return NotFound();
            Response.StatusCode = 404;
            return View("Missing");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(
                new ErrorViewModel
                {
                    RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier,
                }
            );
        }
    }
}
