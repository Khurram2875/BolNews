using BolNews.Persistence.Context;
using BolNews.Web.Services;

namespace BolNews.Web.Middleware;

public sealed class UrlRedirectMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, AppDbContext db, UrlRedirectCache redirectCache)
    {
        var path = context.Request.Path.Value ?? "/";
        var redirects = await redirectCache.GetAsync(db, context.RequestAborted);
        if (redirects.TryGetValue(path.TrimEnd('/'), out var redirect) ||
            (path == "/" && redirects.TryGetValue(path, out redirect)))
        {
            context.Response.StatusCode = redirect.IsPermanent ? StatusCodes.Status301MovedPermanently : StatusCodes.Status302Found;
            context.Response.Headers.Location = redirect.DestinationUrl;
            return;
        }

        await next(context);
    }
}
