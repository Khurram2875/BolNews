using BolNews.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BolNews.Web.Filters;

/// <summary>
/// Every signed-in account must have an authenticator app (TOTP) as its second factor.
/// Anyone signed in without one is sent to the set-up page before they can use any other page.
/// The Account controller (login, set-up, logout, change password) is exempt so the set-up can be completed.
/// </summary>
public sealed class TwoFactorEnrollmentFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var http = context.HttpContext;
        var controller = context.RouteData.Values["controller"]?.ToString();
        var area = context.RouteData.Values["area"]?.ToString();
        var isAccount = string.Equals(controller, "Account", StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(area);

        if (!isAccount && http.User.Identity?.IsAuthenticated == true)
        {
            var users = http.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await users.GetUserAsync(http.User);
            if (user != null && !await users.GetTwoFactorEnabledAsync(user))
            {
                var isAjax = string.Equals(http.Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);
                context.Result = isAjax
                    ? new StatusCodeResult(StatusCodes.Status403Forbidden)
                    : new RedirectToActionResult("EnableAuthenticator", "Account", new { area = "" });
                return;
            }
        }

        await next();
    }
}
