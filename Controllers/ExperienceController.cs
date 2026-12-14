using Microsoft.AspNetCore.Mvc;

namespace ManikantPortFolio.Controllers;

public class ExperienceController : Controller
{
    public IActionResult Index() => Redirect("/#experience");
}
