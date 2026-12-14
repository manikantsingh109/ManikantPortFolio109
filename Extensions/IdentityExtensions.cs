using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ManikantPortFolio.Extensions;

public static class Owner
{
    public static void IdentityServices(this IServiceCollection services)
    {
        services
            .AddIdentityCore<IdentityUser>(o =>
            {
                o.Password.RequiredLength = 14;
                o.Lockout.MaxFailedAccessAttempts = 5;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();
        services.AddScoped<IOwnerAuth, OwnerAuth>();
        services
            .AddAuthentication("Cookies")
            .AddCookie(o =>
            {
                o.Cookie.Name = "__Host-ms";
                o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                o.Cookie.HttpOnly = true;
                o.Cookie.SameSite = SameSiteMode.Strict;
                o.ExpireTimeSpan = TimeSpan.FromMinutes(30);
                o.SlidingExpiration = false;
                o.Events.OnRedirectToLogin = c =>
                {
                    if (c.Request.Path.StartsWithSegments("/admin"))
                        c.Response.Redirect("/admin/login");
                    else
                        c.Response.StatusCode = 401;
                    return Task.CompletedTask;
                };
                o.Events.OnRedirectToAccessDenied = c =>
                {
                    c.Response.StatusCode = 403;
                    return Task.CompletedTask;
                };
                o.Events.OnValidatePrincipal = async c =>
                {
                    var u = await c
                        .HttpContext.RequestServices.GetRequiredService<UserManager<IdentityUser>>()
                        .GetUserAsync(c.Principal!);
                    if (
                        u?.TwoFactorEnabled != true
                        || !await c
                            .HttpContext.RequestServices.GetRequiredService<
                                UserManager<IdentityUser>
                            >()
                            .IsInRoleAsync(u, "Owner")
                        || u.SecurityStamp != c.Principal!.FindFirstValue("stamp")
                    )
                        c.RejectPrincipal();
                };
            });
        services.AddAuthorization(o =>
            o.AddPolicy("owner", p =>
                p.RequireAuthenticatedUser().RequireUserName("owner").RequireRole("Owner")
            )
        );
        services.AddAntiforgery(o =>
        {
            o.HeaderName = "X-CSRF";
            o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            o.Cookie.SameSite = SameSiteMode.Strict;
        });
    }

    public static async Task Provision(IServiceProvider provider, bool recover)
    {
        using var scope = provider.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var u = await users.FindByNameAsync("owner");
        if (u != null && !recover)
            throw new InvalidOperationException("Owner exists. Use recover-owner.");
        Console.Write("New password (14+ characters, mixed case, digit, symbol): ");
        string pwd = "";
        while (true)
        {
            var k = Console.ReadKey(true);
            if (k.Key == ConsoleKey.Enter)
                break;
            if (k.Key == ConsoleKey.Backspace)
            {
                if (pwd.Length > 0)
                    pwd = pwd[..^1];
            }
            else if (!char.IsControl(k.KeyChar))
                pwd += k.KeyChar;
        }
        void Check(IdentityResult r)
        {
            if (!r.Succeeded)
                throw new InvalidOperationException(string.Join(",", r.Errors.Select(e => e.Code)));
        }
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await using var tx = await db.Database.BeginTransactionAsync();
        if (u == null)
        {
            u = new("owner");
            Check(await users.CreateAsync(u, pwd));
        }
        else
        {
            Check(
                await users.ResetPasswordAsync(
                    u,
                    await users.GeneratePasswordResetTokenAsync(u),
                    pwd
                )
            );
            Check(await users.SetLockoutEndDateAsync(u, null));
        }
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        if (!await roles.RoleExistsAsync("Owner"))
            Check(await roles.CreateAsync(new("Owner")));
        if (!await users.IsInRoleAsync(u, "Owner"))
            Check(await users.AddToRoleAsync(u, "Owner"));
        Check(await users.ResetAuthenticatorKeyAsync(u));
        Console.WriteLine(
            "\nEnter this private setup key into your authenticator: "
                + await users.GetAuthenticatorKeyAsync(u)
        );
        Console.Write("Verify TOTP: ");
        if (
            !await users.VerifyTwoFactorTokenAsync(
                u,
                TokenOptions.DefaultAuthenticatorProvider,
                Console.ReadLine() ?? ""
            )
        )
            throw new InvalidOperationException("Invalid code");
        Check(await users.SetTwoFactorEnabledAsync(u, true));
        await tx.CommitAsync();
        Console.WriteLine("Owner ready.");
    }
}
