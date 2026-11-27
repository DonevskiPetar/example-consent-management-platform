namespace ConsentService.Api.Common;

public static class ConsentDates
{
    /// <summary>
    /// Adds calendar months in UTC. Month ends are clamped, so 31 Jan + 1 month is 28/29 Feb.
    /// Use this rather than AddDays, which drifts across leap years.
    /// </summary>
    public static DateTimeOffset AddCalendarMonths(DateTimeOffset from, int months) =>
        from.ToUniversalTime().AddMonths(months);

    /// <summary>True once the given number of calendar months have passed since <paramref name="from"/>.</summary>
    public static bool HasElapsed(DateTimeOffset from, int months, DateTimeOffset now) =>
        now.ToUniversalTime() >= AddCalendarMonths(from, months);
}
