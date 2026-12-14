using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace ManikantPortFolio.Extensions;

public static class ServiceCollectionExtensions
{
    public static void ConfigurePortfolio(this WebApplicationBuilder b)
    {
        var config = b.Configuration;
        b.Services.AddPortfolio(config);
        b.Services.AddOpenApi();

        b.Services.Configure<Microsoft.AspNetCore.Routing.RouteHandlerOptions>(options =>
            options.ThrowOnBadRequest = false
        );
        if (!b.Environment.IsDevelopment())
        {
            b.Logging.ClearProviders();
            b.Logging.AddConsole(o => o.FormatterName = "portfolio")
                .AddConsoleFormatter<ProductionFormatter, Microsoft.Extensions.Logging.Console.ConsoleFormatterOptions>();
        }
        b.Services.AddProblemDetails(o =>
            o.CustomizeProblemDetails = c =>
                c.ProblemDetails.Extensions["traceId"] = c.HttpContext.TraceIdentifier
        );
        b.Services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = 429;
            o.OnRejected = (ctx, _) =>
            {
                ctx.HttpContext.Response.Headers.RetryAfter = "600";
                return ValueTask.CompletedTask;
            };
            foreach (var policy in new[] { "contact", "ai", "login", "views" })
                o.AddPolicy(policy, c =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        c.Connection.RemoteIpAddress?.ToString() ?? "local",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = policy switch
                            {
                                "ai" => 10,
                                "views" => 100,
                                "login" => 15,
                                _ => 5,
                            },
                            Window = TimeSpan.FromMinutes(10),
                        }
                    )
                );
        });

        b.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 6 * 1024 * 1024);

        if (
            b.Environment.IsDevelopment()
            && config.GetValue<int>("Session:ExpirySeconds") is > 0 and < 1800
        )
            b.Services.PostConfigure<Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions>(
                "Cookies",
                o =>
                    o.ExpireTimeSpan = TimeSpan.FromSeconds(
                        config.GetValue<int>("Session:ExpirySeconds")
                    )
            );
    }
}
