using Microsoft.AspNetCore.Mvc;

namespace ManikantPortFolio.Controllers;

public class AboutController : Controller
{
    public IActionResult Index() => Redirect("/#about");
}
