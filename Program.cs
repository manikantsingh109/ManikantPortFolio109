using ManikantPortFolio.Extensions;
using ManikantPortFolio.Middleware;

var builder = WebApplication.CreateBuilder(args);
builder.ConfigurePortfolio();
var app = builder.Build();
#if PORTFOLIO_TEST
if (args.Contains("fixture-test"))
{
    await TestFixture.Run(app.Services);
    return;
}
#endif
if (args.Contains("owner") || args.Contains("recover-owner"))
{
    await Owner.Provision(app.Services, args.Contains("recover-owner"));
    return;
}
if (args.Contains("seed"))
{
    if (!app.Environment.IsDevelopment())
        throw new InvalidOperationException("Seed is local only");
    using var scope = app.Services.CreateScope();
    await scope
        .ServiceProvider.GetRequiredService<ISeedRepository>()
        .Seed("../content/public.json");
    return;
}
if (!app.Environment.IsDevelopment())
{
    if (
        string.IsNullOrEmpty(app.Configuration["Storage:Root"])
        || string.IsNullOrEmpty(app.Configuration["Site:BaseUrl"])
    )
        throw new InvalidOperationException("Configure Site:BaseUrl and private Storage:Root");
    app.UseHsts();
}
else
    app.MapOpenApi();
app.UseExceptionHandler(error =>
    error.Run(async ctx =>
    {
        var ex = ctx
            .Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()
            ?.Error;
        app.Logger.LogError("Unhandled {Type} at {Trace}", ex?.GetType().Name, ctx.TraceIdentifier);
        if (ctx.Request.Path.StartsWithSegments("/api"))
            await Results
                .Problem(statusCode: 500, title: "Request could not be completed")
                .ExecuteAsync(ctx);
        else
        {
            ctx.Response.StatusCode = 500;
            await ctx.Response.WriteAsync(
                "The page could not be loaded. Reference " + ctx.TraceIdentifier
            );
        }
    })
);
app.UseStatusCodePages(async c =>
{
    if (c.HttpContext.Request.Path.StartsWithSegments("/api"))
        await Results
            .Problem(statusCode: c.HttpContext.Response.StatusCode)
            .ExecuteAsync(c.HttpContext);
});
app.UseMiddleware<SecurityHeaders>();
if (!app.Environment.IsDevelopment() || !app.Configuration.GetValue<bool>("Tests:Http"))
    app.UseHttpsRedirection();
if (app.Configuration.GetValue<bool>("Demo"))
{
    if (!app.Environment.IsDevelopment())
        throw new InvalidOperationException("Development only");
    app.Use(
        async (ctx, next) =>
        {
            var path = ctx.Request.Path;
            if (
                !HttpMethods.IsGet(ctx.Request.Method)
                || path.StartsWithSegments("/admin")
                || path.StartsWithSegments("/api/v1/admin")
                || path.StartsWithSegments("/api/v1/auth")
                || path.StartsWithSegments("/media")
                || path == "/api/v1/resume"
            )
            {
                ctx.Response.StatusCode = 503;
                return;
            }
            await next();
        }
    );
}
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();
app.Run();
