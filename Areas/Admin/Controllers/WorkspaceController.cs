using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ManikantPortFolio.Areas.Admin.Controllers;

[
    Area("Admin"),
    Route("admin"),
    Authorize(Policy = "owner"),
    ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)
]
public class WorkspaceController(IAdminService admin) : Controller
{
    [AllowAnonymous, HttpGet("login")]
    public IActionResult Login() =>
        User.Identity?.IsAuthenticated == true ? Redirect("/admin/dashboard") : View();

    [HttpGet(""), HttpGet("{section}")]
    public async Task<IActionResult> Index(
        string section = "dashboard",
        int page = 1,
        string? status = null,
        int days = 30
    )
    {
        var model = await admin.Workspace(section, page, status, days);
        return model == null ? NotFound() : View(model);
    }
}
