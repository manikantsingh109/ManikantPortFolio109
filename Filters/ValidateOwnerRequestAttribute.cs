using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ManikantPortFolio.Filters;

public sealed class ValidateOwnerRequestAttribute : Attribute, IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var ctx = context.HttpContext;
        ctx.Response.Headers.CacheControl = "no-store";
        if (
            !HttpMethods.IsGet(ctx.Request.Method)
            && !await ctx
                .RequestServices.GetRequiredService<IAntiforgery>()
                .IsRequestValidAsync(ctx)
        )
            context.Result = new StatusCodeResult(403);
    }
}
