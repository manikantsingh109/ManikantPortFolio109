namespace ManikantPortFolio.Middleware;

public class SecurityHeaders(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext ctx)
    {
        var h = ctx.Response.Headers;
        h["X-Content-Type-Options"] = "nosniff";
        h["Referrer-Policy"] = "strict-origin-when-cross-origin";
        h["X-Frame-Options"] = "DENY";
        h["Content-Security-Policy"] =
            "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; object-src 'none'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";
        if (
            ctx.Request.Path.StartsWithSegments("/admin")
            || ctx.Request.Path.StartsWithSegments("/api")
        )
        {
            h["X-Robots-Tag"] = "noindex";
            h.CacheControl = "no-store";
        }
        return next(ctx);
    }
}
