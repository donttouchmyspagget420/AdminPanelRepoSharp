namespace AdminPanelRepoSharp.Middleware;

public class UserMiddleware
{
    private readonly RequestDelegate _next;

    public UserMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/User/Error") || context.Request.Path.StartsWithSegments("/Auth"))
        {
            await _next(context);
            return;
        }

        if (context.User.Identity?.IsAuthenticated == false)
        {
            context.Response.Redirect("/User/Error");
            return;
        }

        await _next(context);
    }
}
