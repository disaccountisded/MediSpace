namespace MultiMediaRoomReservationSystem.Services;

// The school is in the Philippines (UTC+8), but hosts such as Railway run on UTC.
// Using this clock everywhere makes "today" and "now" the same on every server.
public static class AppClock
{
    private static readonly TimeZoneInfo Zone = FindZone();

    private static TimeZoneInfo FindZone()
    {
        foreach (var id in new[] { "Asia/Manila", "Singapore Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }
        return TimeZoneInfo.CreateCustomTimeZone("PHT", TimeSpan.FromHours(8), "Philippine Time", "PHT");
    }

    public static DateTime Now => TimeZoneInfo.ConvertTime(DateTime.UtcNow, Zone);
    public static DateTime Today => Now.Date;
}
