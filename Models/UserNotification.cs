using System.ComponentModel.DataAnnotations;

namespace TuneCartASP.Models;

public class UserNotification
{
    public int Id { get; set; }

    [Required, MaxLength(255)]
    public string UserId { get; set; } = string.Empty;

    [Required, MaxLength(128)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(1000)]
    public string Message { get; set; } = string.Empty;

    [Required, MaxLength(64)]
    public string Category { get; set; } = string.Empty;

    [Required, MaxLength(64)]
    public string ActionLabel { get; set; } = string.Empty;

    [MaxLength(512)]
    public string? ActionUrl { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsRead { get; set; }

    public DateTime? ReadAt { get; set; }
}

public sealed class NotificationsIndexViewModel
{
    public IReadOnlyList<UserNotification> Notifications { get; init; } = [];
    public string Filter { get; init; } = "All";
    public string? Search { get; init; }
    public int UnreadCount { get; init; }
}
