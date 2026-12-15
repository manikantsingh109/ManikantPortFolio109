using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;

namespace ManikantPortFolio.Extensions;

public static class Owner
{
    public static void IdentityServices(this IServiceCollection services)
    {
        services.AddSingleton<IPasswordHasher<OwnerAccount>, PasswordHasher<OwnerAccount>>();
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
                    var db = c.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
                    var name = c.Principal?.Identity?.Name;
                    var stamp = c.Principal?.FindFirstValue("stamp");
                    var u = name == null
                        ? null
                        : await db.Owners.AsNoTracking().SingleOrDefaultAsync(x => x.UserName == name);
                    if (u?.TwoFactorEnabled != true || u.SecurityStamp != stamp)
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
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<OwnerAccount>>();
        var u = await db.Owners.SingleOrDefaultAsync(x => x.UserName == "owner");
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
        if (!OwnerAuth.IsValidPassword(pwd))
            throw new InvalidOperationException("Password requires 14+ chars with upper, lower, digit and symbol.");

        var key = Totp.GenerateSecret();
        if (u == null)
        {
            u = new OwnerAccount
            {
                UserName = "owner",
                PasswordHash = "",
                AuthenticatorKey = key,
            };
            u.PasswordHash = hasher.HashPassword(u, pwd);
            db.Owners.Add(u);
        }
        else
        {
            u.PasswordHash = hasher.HashPassword(u, pwd);
            u.SecurityStamp = Guid.NewGuid().ToString("N");
            u.AuthenticatorKey = key;
            u.AccessFailedCount = 0;
            u.LockoutEndUtc = null;
        }
        Console.WriteLine("\nEnter this private setup key into your authenticator: " + key);
        Console.Write("Verify TOTP: ");
        if (!Totp.Verify(key, Console.ReadLine() ?? ""))
            throw new InvalidOperationException("Invalid code");
        u.TwoFactorEnabled = true;
        await db.SaveChangesAsync();
        Console.WriteLine("Owner ready.");
    }
}

internal static class Totp
{
    const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static string GenerateSecret()
    {
        var bytes = RandomNumberGenerator.GetBytes(20);
        var chars = new char[32];
        int buffer = 0, bits = 0, index = 0;
        foreach (var b in bytes)
        {
            buffer = (buffer << 8) | b;
            bits += 8;
            while (bits >= 5)
            {
                chars[index++] = Alphabet[(buffer >> (bits - 5)) & 31];
                bits -= 5;
            }
        }
        return new string(chars, 0, index);
    }

    public static bool Verify(string secret, string code)
    {
        code = code.Trim();
        if (code.Length != 6 || !int.TryParse(code, out _))
            return false;
        var key = DecodeBase32(secret);
        if (key.Length == 0)
            return false;
        var step = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;
        for (long offset = -1; offset <= 1; offset++)
        {
            var expected = ComputeCode(key, step + offset);
            if (CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.ASCII.GetBytes(expected),
                System.Text.Encoding.ASCII.GetBytes(code)))
                return true;
        }
        return false;
    }

    static string ComputeCode(byte[] key, long step)
    {
        Span<byte> counter = stackalloc byte[8];
        System.Buffers.Binary.BinaryPrimitives.WriteInt64BigEndian(counter, step);
        Span<byte> hash = stackalloc byte[20];
        HMACSHA1.HashData(key, counter, hash);
        int offset = hash[^1] & 0x0F;
        int binary = ((hash[offset] & 0x7F) << 24)
            | ((hash[offset + 1] & 0xFF) << 16)
            | ((hash[offset + 2] & 0xFF) << 8)
            | (hash[offset + 3] & 0xFF);
        return (binary % 1_000_000).ToString("D6");
    }

    static byte[] DecodeBase32(string input)
    {
        var list = new List<byte>();
        int buffer = 0, bits = 0;
        foreach (var ch in input.ToUpperInvariant())
        {
            int val = Alphabet.IndexOf(ch);
            if (val < 0)
                continue;
            buffer = (buffer << 5) | val;
            bits += 5;
            if (bits >= 8)
            {
                list.Add((byte)(buffer >> (bits - 8)));
                bits -= 8;
            }
        }
        return [.. list];
    }
}
