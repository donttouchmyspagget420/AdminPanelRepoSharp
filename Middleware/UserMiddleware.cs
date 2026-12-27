using System.Security.Claims;
using AdminPanelRepoSharp.Data;
using AdminPanelRepoSharp.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;

namespace AdminPanelRepoSharp.Middleware;

public class UserMiddleware
{
    private readonly RequestDelegate _next;

    public UserMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context,
        AppDbContext db,
        ILogger<UserMiddleware> logger)
    {
        if (!(context.User.Identity?.IsAuthenticated ?? false))
        {
            await _next(context);
            return;
        }

        var path = context.Request.Path;
        if (path.StartsWithSegments("/Auth") || IsStaticAsset(path))
        {
            await _next(context);
            return;
        }

        var idValue = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idValue, out var userId))
        {
            await RejectAsync(context, logger, "Your session is no longer valid. Please log in again.");
            return;
        }

        var user = await db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.Id, u.Status })
            .FirstOrDefaultAsync(context.RequestAborted);

        if (user is null)
        {
            await RejectAsync(context, logger, "Your account no longer exists. Please log in again.");
            return;
        }

        if (user.Status == UserStatus.Blocked)
        {
            await RejectAsync(context, logger, "Your account has been blocked. Please contact an administrator.");
            return;
        }

        await _next(context);
    }

    private static bool IsStaticAsset(PathString path)
    {
        if (path.StartsWithSegments("/lib") ||
            path.StartsWithSegments("/css") ||
            path.StartsWithSegments("/js") ||
            path.StartsWithSegments("/favicon.ico"))
        {
            return true;
        }

        var extension = Path.GetExtension(path.Value);
        return extension is ".css" or ".js" or ".ico" or ".map" or ".woff" or ".woff2" or ".png" or ".jpg" or ".jpeg" or ".gif" or ".svg";
    }

    private static async Task RejectAsync(HttpContext context, ILogger logger, string message)
    {
        logger.LogInformation("Rejecting request for blocked or deleted user {UserId}.", context.User.FindFirstValue(ClaimTypes.NameIdentifier));

        var tempDataFactory = context.RequestServices.GetRequiredService<ITempDataDictionaryFactory>();
        var tempData = tempDataFactory.GetTempData(context);
        tempData["ErrorMessage"] = message;
        tempData.Save();

        await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        context.Response.Redirect("/Auth/Login");
    }
}
