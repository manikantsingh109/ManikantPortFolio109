using Microsoft.AspNetCore.Mvc;

namespace ManikantPortFolio.Controllers;

public class ContactController(IContactService contacts) : Controller
{
    public IActionResult Index() => Redirect("/#contact");

    [HttpPost("/api/v1/contact")]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("contact")]
    public Task<IResult> Submit([FromBody] Contact input) => contacts.Submit(input);
}
