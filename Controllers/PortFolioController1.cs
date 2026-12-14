using Microsoft.AspNetCore.Mvc;

namespace ManikantPortFolio.Controllers
{
    public class PortFolioController1 : Controller
    {
        public IActionResult Index()
        {
            return RedirectToAction("Index", "Home");
        }
    }
}
