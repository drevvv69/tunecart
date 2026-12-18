namespace TuneCartASP.Services;

public static class NotificationTimeFormatter
{
    public static string Format(DateTime createdAt, DateTime? now = null)
    {
        var current = now ?? DateTime.UtcNow;
        var elapsed = current - (createdAt.Kind == DateTimeKind.Local
            ? createdAt.ToUniversalTime()
            : DateTime.SpecifyKind(createdAt, DateTimeKind.Utc));

        if (elapsed < TimeSpan.Zero)
        {
            elapsed = TimeSpan.Zero;
        }

        if (elapsed < TimeSpan.FromMinutes(1))
        {
            return "Just now";
        }

        if (elapsed < TimeSpan.FromHours(1))
        {
            var minutes = (int)elapsed.TotalMinutes;
            return $"{minutes} minute{(minutes == 1 ? string.Empty : "s")} ago";
        }

        if (elapsed < TimeSpan.FromDays(1))
        {
            var hours = (int)elapsed.TotalHours;
            return $"{hours} hour{(hours == 1 ? string.Empty : "s")} ago";
        }

        if (elapsed < TimeSpan.FromDays(7))
        {
            var days = (int)elapsed.TotalDays;
            return $"{days} day{(days == 1 ? string.Empty : "s")} ago";
        }

        return createdAt.ToLocalTime().ToString("MMM d, yyyy");
    }
}
