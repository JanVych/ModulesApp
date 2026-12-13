using ModulesApp.Models.History;

namespace ModulesApp.Helpers;

public static class HistoryBucket
{
    // Returns the UTC start of the bucket that contains the given UTC time.
    // Buckets are aligned to the local wall clock, 4/12/24 h buckets to local midnight.
    public static DateTime GetStart(DateTime utc, HistoryInterval interval, TimeZoneInfo timeZone)
    {
        var intervalTicks = (long)interval * TimeSpan.TicksPerMinute;
        var local = TimeZoneInfo.ConvertTimeFromUtc(utc, timeZone);

        if (interval <= HistoryInterval.Hour1)
        {
            // subtract the local remainder from the UTC instant, so DST changes never shift or merge buckets
            var remainder = local.TimeOfDay.Ticks % intervalTicks;
            return new DateTime(utc.Ticks - remainder, DateTimeKind.Utc);
        }

        var localStart = DateTime.SpecifyKind(
            local.Date.AddTicks(local.TimeOfDay.Ticks / intervalTicks * intervalTicks),
            DateTimeKind.Unspecified);

        // a boundary inside a DST gap does not exist, use the first valid time after it
        while (timeZone.IsInvalidTime(localStart))
        {
            localStart = localStart.AddMinutes(1);
        }
        return TimeZoneInfo.ConvertTimeToUtc(localStart, timeZone);
    }
}
