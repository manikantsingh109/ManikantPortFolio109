using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ManikantPortFolio.Services;

public record Login(string? Password, string? Code);

public interface IOwnerAuth
{
    Task<IResult> LoginUser(Login input, HttpContext ctx);
    Task<IResult> Change(PasswordChange input, HttpContext ctx);
    Task<IResult> Logout(HttpContext ctx);
}

public class OwnerAuth(UserManager<IdentityUser> users) : IOwnerAuth
{
    public async Task<IResult> LoginUser(Login input, HttpContext ctx)
    {
        var user = await users.FindByNameAsync("owner");
        if (user == null || !await users.IsInRoleAsync(user, "Owner"))
            return Results.Unauthorized();
        if (await users.IsLockedOutAsync(user))
        {
            ctx.Response.Headers.RetryAfter = "900";
            return Results.StatusCode(429);
        }
        if (
            !user.TwoFactorEnabled
            || !await users.CheckPasswordAsync(user, input.Password ?? "")
            || !await users.VerifyTwoFactorTokenAsync(
                user,
                TokenOptions.DefaultAuthenticatorProvider,
                input.Code ?? ""
            )
        )
        {
            await users.AccessFailedAsync(user);
            return Results.Unauthorized();
        }
        await users.ResetAccessFailedCountAsync(user);
        await ctx.SignInAsync(
            new ClaimsPrincipal(
                new ClaimsIdentity(
                    [
                        new(ClaimTypes.NameIdentifier, user.Id),
                        new(ClaimTypes.Name, "owner"),
                        new(ClaimTypes.Role, "Owner"),
                        new("stamp", user.SecurityStamp!),
                    ],
                    "Cookies"
                )
            )
        );
        return Results.Ok(new { owner = true });
    }

    public async Task<IResult> Logout(HttpContext ctx)
    {
        var u = await users.GetUserAsync(ctx.User);
        if (u != null)
            await users.UpdateSecurityStampAsync(u);
        await ctx.SignOutAsync();
        return Results.NoContent();
    }

    public async Task<IResult> Change(PasswordChange input, HttpContext ctx)
    {
        var u = await users.GetUserAsync(ctx.User);
        if (u == null)
            return Results.Unauthorized();
        var result = await users.ChangePasswordAsync(u, input.CurrentPassword, input.NewPassword);
        if (!result.Succeeded)
            return Results.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    { "password", result.Errors.Select(e => e.Description).ToArray() },
                }
            );
        await ctx.SignOutAsync();
        return Results.NoContent();
    }
}
