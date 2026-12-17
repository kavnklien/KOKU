namespace ANQS.COMP019.Web.Services;

/// <summary>
/// Centralizes UTC comparisons and Asia/Manila (UTC+8) display conversions via TimeProvider.
/// </summary>
public static class KokuTime
{
    public static readonly TimeZoneInfo ManilaZone = ResolveManilaZone();

    public static DateTime UtcNow(TimeProvider timeProvider) =>
        timeProvider.GetUtcNow().UtcDateTime;

    public static DateTime ManilaNow(TimeProvider timeProvider) =>
        TimeZoneInfo.ConvertTimeFromUtc(UtcNow(timeProvider), ManilaZone);

    public static DateTime ToManila(DateTime utcDateTime)
    {
        var utc = utcDateTime.Kind == DateTimeKind.Utc
            ? utcDateTime
            : DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);

        return TimeZoneInfo.ConvertTimeFromUtc(utc, ManilaZone);
    }

    public static DateTime ConvertManilaLocalToUtc(DateTime localOrUnspecified) =>
        localOrUnspecified.Kind switch
        {
            DateTimeKind.Utc => localOrUnspecified,
            DateTimeKind.Local => localOrUnspecified.ToUniversalTime(),
            _ => TimeZoneInfo.ConvertTimeToUtc(
                DateTime.SpecifyKind(localOrUnspecified, DateTimeKind.Unspecified),
                ManilaZone)
        };

    private static TimeZoneInfo ResolveManilaZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Asia/Manila");
        }
        catch (TimeZoneNotFoundException)
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Singapore Standard Time");
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.CreateCustomTimeZone(
                    "Asia/Manila",
                    TimeSpan.FromHours(8),
                    "Philippine Standard Time",
                    "PST");
            }
        }
    }
}
