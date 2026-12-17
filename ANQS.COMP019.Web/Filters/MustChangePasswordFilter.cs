using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ANQS.COMP019.Web.Filters;

/// <summary>
/// Redirects authenticated users with a pending temporary password reset to /Account/ChangePassword.
/// </summary>
public sealed class MustChangePasswordFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        var user = context.HttpContext.User;

        if (user.Identity?.IsAuthenticated == true &&
            user.HasClaim("MustChangePassword", bool.TrueString))
        {
            var controller = context.RouteData.Values["controller"]?.ToString();
            var action = context.RouteData.Values["action"]?.ToString();

            var isAllowed =
                (string.Equals(controller, "Account", StringComparison.OrdinalIgnoreCase) &&
                 (string.Equals(action, "ChangePassword", StringComparison.OrdinalIgnoreCase) ||
                  string.Equals(action, "Logout", StringComparison.OrdinalIgnoreCase) ||
                  string.Equals(action, "AccessDenied", StringComparison.OrdinalIgnoreCase))) ||
                (string.Equals(controller, "Home", StringComparison.OrdinalIgnoreCase) &&
                 string.Equals(action, "Error", StringComparison.OrdinalIgnoreCase));

            if (!isAllowed)
            {
                context.Result = new RedirectToActionResult("ChangePassword", "Account", null);
                return;
            }
        }

        await next();
    }
}
