namespace BuildingBlocks.Common.Extensions;

/// <summary>
/// Extension methods for DateTime manipulation
/// </summary>
public static class DateTimeExtensions
{
    /// <summary>
    /// Convert to Unix timestamp (seconds since epoch)
    /// </summary>
    public static long ToUnixTimestamp(this DateTime dateTime)
    {
        return new DateTimeOffset(dateTime).ToUnixTimeSeconds();
    }

    /// <summary>
    /// Convert to Unix timestamp in milliseconds
    /// </summary>
    public static long ToUnixTimestampMilliseconds(this DateTime dateTime)
    {
        return new DateTimeOffset(dateTime).ToUnixTimeMilliseconds();
    }

    /// <summary>
    /// Create DateTime from Unix timestamp
    /// </summary>
    public static DateTime FromUnixTimestamp(long timestamp)
    {
        return DateTimeOffset.FromUnixTimeSeconds(timestamp).DateTime;
    }

    /// <summary>
    /// Create DateTime from Unix timestamp in milliseconds
    /// </summary>
    public static DateTime FromUnixTimestampMilliseconds(long timestamp)
    {
        return DateTimeOffset.FromUnixTimeMilliseconds(timestamp).DateTime;
    }

    /// <summary>
    /// Get the start of day (midnight)
    /// </summary>
    public static DateTime StartOfDay(this DateTime dateTime)
    {
        return dateTime.Date;
    }

    /// <summary>
    /// Get the end of day (23:59:59.999)
    /// </summary>
    public static DateTime EndOfDay(this DateTime dateTime)
    {
        return dateTime.Date.AddDays(1).AddTicks(-1);
    }

    /// <summary>
    /// Get the start of month
    /// </summary>
    public static DateTime StartOfMonth(this DateTime dateTime)
    {
        return new DateTime(dateTime.Year, dateTime.Month, 1, 0, 0, 0, dateTime.Kind);
    }

    /// <summary>
    /// Get the end of month
    /// </summary>
    public static DateTime EndOfMonth(this DateTime dateTime)
    {
        return dateTime.StartOfMonth().AddMonths(1).AddTicks(-1);
    }

    /// <summary>
    /// Get the start of year
    /// </summary>
    public static DateTime StartOfYear(this DateTime dateTime)
    {
        return new DateTime(dateTime.Year, 1, 1, 0, 0, 0, dateTime.Kind);
    }

    /// <summary>
    /// Get the end of year
    /// </summary>
    public static DateTime EndOfYear(this DateTime dateTime)
    {
        return new DateTime(dateTime.Year, 12, 31, 23, 59, 59, 999, dateTime.Kind);
    }

    /// <summary>
    /// Get the start of week (Monday)
    /// </summary>
    public static DateTime StartOfWeek(this DateTime dateTime, DayOfWeek startOfWeek = DayOfWeek.Monday)
    {
        var diff = (7 + (dateTime.DayOfWeek - startOfWeek)) % 7;
        return dateTime.AddDays(-1 * diff).Date;
    }

    /// <summary>
    /// Get the end of week (Sunday)
    /// </summary>
    public static DateTime EndOfWeek(this DateTime dateTime, DayOfWeek startOfWeek = DayOfWeek.Monday)
    {
        return dateTime.StartOfWeek(startOfWeek).AddDays(7).AddTicks(-1);
    }

    /// <summary>
    /// Check if date is today
    /// </summary>
    public static bool IsToday(this DateTime dateTime)
    {
        return dateTime.Date == DateTime.Today;
    }

    /// <summary>
    /// Check if date is in the past
    /// </summary>
    public static bool IsPast(this DateTime dateTime)
    {
        return dateTime < DateTime.Now;
    }

    /// <summary>
    /// Check if date is in the future
    /// </summary>
    public static bool IsFuture(this DateTime dateTime)
    {
        return dateTime > DateTime.Now;
    }

    /// <summary>
    /// Check if date is weekend
    /// </summary>
    public static bool IsWeekend(this DateTime dateTime)
    {
        return dateTime.DayOfWeek == DayOfWeek.Saturday || dateTime.DayOfWeek == DayOfWeek.Sunday;
    }

    /// <summary>
    /// Check if date is weekday
    /// </summary>
    public static bool IsWeekday(this DateTime dateTime)
    {
        return !dateTime.IsWeekend();
    }

    /// <summary>
    /// Get age in years from date
    /// </summary>
    public static int GetAge(this DateTime birthDate)
    {
        var today = DateTime.Today;
        var age = today.Year - birthDate.Year;

        if (birthDate.Date > today.AddYears(-age))
            age--;

        return age;
    }

    /// <summary>
    /// Get relative time string (e.g., "2 hours ago", "in 3 days")
    /// </summary>
    public static string ToRelativeTime(this DateTime dateTime)
    {
        var timeSpan = DateTime.Now - dateTime;

        if (timeSpan <= TimeSpan.Zero)
        {
            timeSpan = timeSpan.Negate();

            return timeSpan switch
            {
                { TotalSeconds: < 60 } => "in a few seconds",
                { TotalMinutes: < 2 } => "in a minute",
                { TotalMinutes: < 60 } => $"in {(int)timeSpan.TotalMinutes} minutes",
                { TotalHours: < 2 } => "in an hour",
                { TotalHours: < 24 } => $"in {(int)timeSpan.TotalHours} hours",
                { TotalDays: < 2 } => "tomorrow",
                { TotalDays: < 30 } => $"in {(int)timeSpan.TotalDays} days",
                { TotalDays: < 60 } => "in a month",
                { TotalDays: < 365 } => $"in {(int)(timeSpan.TotalDays / 30)} months",
                { TotalDays: < 730 } => "in a year",
                _ => $"in {(int)(timeSpan.TotalDays / 365)} years"
            };
        }

        return timeSpan switch
        {
            { TotalSeconds: < 60 } => "a few seconds ago",
            { TotalMinutes: < 2 } => "a minute ago",
            { TotalMinutes: < 60 } => $"{(int)timeSpan.TotalMinutes} minutes ago",
            { TotalHours: < 2 } => "an hour ago",
            { TotalHours: < 24 } => $"{(int)timeSpan.TotalHours} hours ago",
            { TotalDays: < 2 } => "yesterday",
            { TotalDays: < 30 } => $"{(int)timeSpan.TotalDays} days ago",
            { TotalDays: < 60 } => "a month ago",
            { TotalDays: < 365 } => $"{(int)(timeSpan.TotalDays / 30)} months ago",
            { TotalDays: < 730 } => "a year ago",
            _ => $"{(int)(timeSpan.TotalDays / 365)} years ago"
        };
    }

    /// <summary>
    /// Add business days (excluding weekends)
    /// </summary>
    public static DateTime AddBusinessDays(this DateTime dateTime, int days)
    {
        var sign = Math.Sign(days);
        var unsignedDays = Math.Abs(days);
        var result = dateTime;

        for (var i = 0; i < unsignedDays; i++)
        {
            do
            {
                result = result.AddDays(sign);
            }
            while (result.IsWeekend());
        }

        return result;
    }

    /// <summary>
    /// Ensure DateTime is UTC
    /// </summary>
    public static DateTime EnsureUtc(this DateTime dateTime)
    {
        return dateTime.Kind == DateTimeKind.Utc
            ? dateTime
            : DateTime.SpecifyKind(dateTime, DateTimeKind.Utc);
    }

    /// <summary>
    /// Convert to ISO 8601 format
    /// </summary>
    public static string ToIso8601(this DateTime dateTime)
    {
        return dateTime.ToString("o");
    }

    /// <summary>
    /// Get first day of next month
    /// </summary>
    public static DateTime FirstDayOfNextMonth(this DateTime dateTime)
    {
        return dateTime.StartOfMonth().AddMonths(1);
    }

    /// <summary>
    /// Get last day of previous month
    /// </summary>
    public static DateTime LastDayOfPreviousMonth(this DateTime dateTime)
    {
        return dateTime.StartOfMonth().AddTicks(-1);
    }
}
