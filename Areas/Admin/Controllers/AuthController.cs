using ManikantPortFolio.Filters;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ManikantPortFolio.Areas.Admin.Controllers;

[ApiController, Area("Admin"), Route("api/v1/auth"), ValidateOwnerRequest]
public class AuthController(IOwnerAuth owner, IAntiforgery csrf) : ControllerBase
{
    [HttpGet("csrf")]
    public object Token() => new { token = csrf.GetAndStoreTokens(HttpContext).RequestToken };

    [HttpPost("login"), Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("login")]
    public Task<IResult> Login(Login input) => owner.LoginUser(input, HttpContext);

    [Authorize(Policy = "owner"), HttpGet("me")]
    public object Me() => new { owner = true };

    [Authorize(Policy = "owner"), HttpPost("logout")]
    public Task<IResult> Logout() => owner.Logout(HttpContext);
}
