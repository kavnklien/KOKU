using System.Security.Claims;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ANQS.COMP019.Web.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize(Policy = "ActiveUser")]
[AutoValidateAntiforgeryToken]
public class NotificationsApiController(
    IUserShellService userShellService) : ControllerBase
{
    public sealed class MarkReadRequest
    {
        public List<string>? Keys { get; set; }
    }

    // GET: /api/notifications
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> GetNotifications()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var shell = await userShellService.BuildShellAsync(User);
        return Ok(new
        {
            unreadCount = shell.UnreadNotificationCount,
            totalCount = shell.Notifications.Count,
            notifications = shell.Notifications.Select(n => new
            {
                title = n.Title,
                subtitle = n.Subtitle,
                url = n.Url,
                tone = n.Tone,
                eventKey = n.EventKey,
                isUnread = n.IsUnread
            })
        });
    }

    // POST: /api/notifications/mark-read
    [HttpPost("mark-read")]
    public async Task<IActionResult> MarkRead([FromBody] MarkReadRequest? request = null)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var cookieName = NotificationReadState.GetCookieName(userId);
        var existing = NotificationReadState.ParseSeenKeys(Request.Cookies[cookieName]);

        IEnumerable<string> keysToMark;
        if (request?.Keys is { Count: > 0 })
        {
            keysToMark = request.Keys;
        }
        else
        {
            var shell = await userShellService.BuildShellAsync(User);
            keysToMark = shell.Notifications
                .Select(n => n.EventKey)
                .Where(k => !string.IsNullOrWhiteSpace(k));
        }

        var serialized = NotificationReadState.SerializeSeenKeys(existing, keysToMark);

        Response.Cookies.Append(cookieName, serialized, new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = Request.IsHttps,
            Expires = DateTimeOffset.UtcNow.AddDays(30)
        });

        return Ok(new
        {
            unreadCount = 0
        });
    }
}
