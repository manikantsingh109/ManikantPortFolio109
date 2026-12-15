using System.Security.Claims;
using ManikantPortFolio.Extensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;

namespace ManikantPortFolio.Services;

public record Login(string? Password, string? Code);

public interface IOwnerAuth
{
    Task<IResult> LoginUser(Login input, HttpContext ctx);
    Task<IResult> Change(PasswordChange input, HttpContext ctx);
    Task<IResult> Logout(HttpContext ctx);
}

public class OwnerAuth(ApplicationDbContext db, IPasswordHasher<OwnerAccount> hasher) : IOwnerAuth
{
    internal static bool IsValidPassword(string password) =>
        password.Length >= 14
        && password.Any(char.IsUpper)
        && password.Any(char.IsLower)
        && password.Any(char.IsDigit)
        && password.Any(c => !char.IsLetterOrDigit(c));

    public async Task<IResult> LoginUser(Login input, HttpContext ctx)
    {
        var user = await db.Owners.SingleOrDefaultAsync(x => x.UserName == "owner");
        if (user == null)
            return Results.Unauthorized();
        if (user.LockoutEndUtc > DateTimeOffset.UtcNow)
        {
            ctx.Response.Headers.RetryAfter = "900";
            return Results.StatusCode(429);
        }
        var pwdResult = hasher.VerifyHashedPassword(user, user.PasswordHash, input.Password ?? "");
        if (
            !user.TwoFactorEnabled
            || pwdResult == PasswordVerificationResult.Failed
            || !Totp.Verify(user.AuthenticatorKey, input.Code ?? "")
        )
        {
            user.AccessFailedCount++;
            if (user.AccessFailedCount >= 5)
            {
                user.LockoutEndUtc = DateTimeOffset.UtcNow.AddMinutes(15);
                user.AccessFailedCount = 0;
            }
            await db.SaveChangesAsync();
            return Results.Unauthorized();
        }
        if (pwdResult == PasswordVerificationResult.SuccessRehashNeeded)
            user.PasswordHash = hasher.HashPassword(user, input.Password!);
        user.AccessFailedCount = 0;
        user.LockoutEndUtc = null;
        await db.SaveChangesAsync();

        await ctx.SignInAsync(
            new ClaimsPrincipal(
                new ClaimsIdentity(
                    [
                        new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                        new(ClaimTypes.Name, "owner"),
                        new(ClaimTypes.Role, "Owner"),
                        new("stamp", user.SecurityStamp),
                    ],
                    "Cookies"
                )
            )
        );
        return Results.Ok(new { owner = true });
    }

    public async Task<IResult> Logout(HttpContext ctx)
    {
        var u = await db.Owners.SingleOrDefaultAsync(x => x.UserName == "owner");
        if (u != null)
        {
            u.SecurityStamp = Guid.NewGuid().ToString("N");
            await db.SaveChangesAsync();
        }
        await ctx.SignOutAsync();
        return Results.NoContent();
    }

    public async Task<IResult> Change(PasswordChange input, HttpContext ctx)
    {
        var u = await db.Owners.SingleOrDefaultAsync(x => x.UserName == "owner");
        if (u == null)
            return Results.Unauthorized();
        if (hasher.VerifyHashedPassword(u, u.PasswordHash, input.CurrentPassword) == PasswordVerificationResult.Failed)
            return Results.ValidationProblem(
                new Dictionary<string, string[]> { { "password", ["Incorrect password."] } }
            );
        if (!IsValidPassword(input.NewPassword))
            return Results.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    { "password", ["Password must be 14+ characters with mixed case, digit, and symbol."] },
                }
            );
        u.PasswordHash = hasher.HashPassword(u, input.NewPassword);
        u.SecurityStamp = Guid.NewGuid().ToString("N");
        await db.SaveChangesAsync();
        await ctx.SignOutAsync();
        return Results.NoContent();
    }
}
