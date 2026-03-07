namespace DevToolsManager.Middleware;

public class AuthMiddleware
{
    private readonly RequestDelegate _next;
    private static readonly string[] PublicPaths = { "/auth/login" };

    public AuthMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value?.ToLower() ?? "";

        // Allow static files
        if (path.StartsWith("/lib/") || path.StartsWith("/css/") || path.StartsWith("/js/") ||
            path.StartsWith("/uploads/") || path.StartsWith("/favicon"))
        {
            await _next(context);
            return;
        }

        // Allow public paths
        if (PublicPaths.Any(p => path.StartsWith(p)))
        {
            await _next(context);
            return;
        }

        // Check authentication
        var userId = context.Session.GetInt32("UserId");
        if (userId == null)
        {
            context.Response.Redirect("/auth/login");
            return;
        }

        await _next(context);
    }
}

public static class AuthMiddlewareExtensions
{
    public static IApplicationBuilder UseAuthMiddleware(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<AuthMiddleware>();
    }
}
