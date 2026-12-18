using System.Security.Cryptography;
using System.Text;
using ANQS.COMP019.Web.Models;

namespace ANQS.COMP019.Web.Services;

/// <summary>
/// Pure helper for per-user Notification Bell read-state tracking using compact event keys
/// persisted in a per-UserId HttpOnly cookie (zero EF Core migrations).
/// </summary>
public static class NotificationReadState
{
    public const int MaxStoredKeys = 40;
    private const string CookiePrefix = "koku_notif_seen_";
    private const char Separator = '|';

    public static string GetCookieName(string userId) =>
        CookiePrefix + ShortHash(userId ?? string.Empty);

    public static string ShortHash(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input ?? string.Empty));
        return Convert.ToHexString(bytes, 0, 8).ToLowerInvariant();
    }

    public static HashSet<string> ParseSeenKeys(string? cookieValue)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(cookieValue))
        {
            return set;
        }

        foreach (var part in cookieValue.Split(Separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (part.Length <= 80)
            {
                set.Add(part);
            }
        }

        return set;
    }

    public static string SerializeSeenKeys(
        IEnumerable<string> existingKeys,
        IEnumerable<string> newlySeenKeys)
    {
        // Preserve recency: keep existing keys first, then move/append newly seen keys at the end,
        // and retain the most recent MaxStoredKeys entries so cookie size stays bounded.
        var ordered = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        void Append(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return;
            }

            var clean = raw.Trim().Replace(Separator, '_');
            if (clean.Length == 0 || clean.Length > 80)
            {
                return;
            }

            if (seen.Remove(clean))
            {
                ordered.Remove(clean);
            }

            seen.Add(clean);
            ordered.Add(clean);
        }

        if (existingKeys is not null)
        {
            foreach (var key in existingKeys)
            {
                Append(key);
            }
        }

        if (newlySeenKeys is not null)
        {
            foreach (var key in newlySeenKeys)
            {
                Append(key);
            }
        }

        if (ordered.Count > MaxStoredKeys)
        {
            ordered = ordered.Skip(ordered.Count - MaxStoredKeys).ToList();
        }

        return string.Join(Separator, ordered);
    }

    public static (IReadOnlyList<ShellNotificationItem> Items, int UnreadCount) ApplyReadState(
        IReadOnlyList<ShellNotificationItem> items,
        IReadOnlySet<string> seenKeys)
    {
        if (items.Count == 0)
        {
            return (Array.Empty<ShellNotificationItem>(), 0);
        }

        var result = new List<ShellNotificationItem>(items.Count);
        var unreadCount = 0;

        foreach (var item in items)
        {
            var isUnread = string.IsNullOrWhiteSpace(item.EventKey) || !seenKeys.Contains(item.EventKey);
            if (isUnread)
            {
                unreadCount++;
            }

            result.Add(item with { IsUnread = isUnread });
        }

        return (result, unreadCount);
    }
}
