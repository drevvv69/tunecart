using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using TuneCartASP.Models;

namespace TuneCartASP.Data;

internal static class NotificationAuditEventHandler
{
    private static readonly Regex ReservationStatusPattern =
        new(@"Instrument Reservation #(?<id>\d+) status to '(?<status>[^']+)'", RegexOptions.Compiled);
    private static readonly Regex BookingStatusPattern =
        new(@"Studio Booking #(?<id>\d+) status to '(?<status>[^']+)'", RegexOptions.Compiled);
    private static readonly Regex RoleChangePattern =
        new(@"Changed role for (?<email>.+?) from '(?<old>[^']*)' to '(?<new>[^']*)'\.", RegexOptions.Compiled);
    private static readonly Regex AccountStatusPattern =
        new(@"(?:Activated|Suspended) account (?<email>.+)\.", RegexOptions.Compiled);
    private static readonly Regex ProvisionPattern =
        new(@"Provisioned (?:Staff|Manager) account for .+\((?<email>[^()]+)\)\.", RegexOptions.Compiled);

    public static async Task AddNotificationsAsync(
        ApplicationDbContext context,
        CancellationToken cancellationToken)
    {
        var auditLogs = context.ChangeTracker.Entries<AuditLog>()
            .Where(entry => entry.State == EntityState.Added)
            .Select(entry => entry.Entity)
            .ToList();

        foreach (var audit in auditLogs)
        {
            if (audit.Module == "Sales" && audit.Action is "ONLINE_ORDER" or "CUSTOMER_SALE")
            {
                Add(context, audit.UserId, "Order placed",
                    $"Your order was received. {audit.Description}",
                    "Orders",
                    "View orders",
                    "/Account/MyBookings");
                await AddOperationsNotificationsAsync(
                    context,
                    "New customer order",
                    audit.Description,
                    "Orders",
                    "Review orders",
                    "/Staff/Dashboard",
                    cancellationToken);
            }
            else if (audit.Module == "Reservations" && audit.Action == "RESERVATION_REQUEST")
            {
                Add(context, audit.UserId, "Reservation requested",
                    $"Your instrument reservation request was received. {audit.Description}",
                    "Reservations",
                    "View reservation",
                    "/Reservations/Index");
                await AddOperationsNotificationsAsync(
                    context,
                    "New instrument reservation",
                    audit.Description,
                    "Reservations",
                    "Review reservations",
                    "/Staff/Dashboard",
                    cancellationToken);
            }
            else if (audit.Module == "Studio" && audit.Action == "BOOKING_REQUEST")
            {
                Add(context, audit.UserId, "Studio booking requested",
                    $"Your studio booking request was received. {audit.Description}",
                    "Bookings",
                    "View booking",
                    "/Account/MyBookings");
                await AddOperationsNotificationsAsync(
                    context,
                    "New studio booking",
                    audit.Description,
                    "Bookings",
                    "Review bookings",
                    "/Staff/Dashboard",
                    cancellationToken);
            }
            else if (audit.Module == "Reservations" && audit.Action == "STATUS_UPDATE")
            {
                await AddReservationStatusNotificationAsync(context, audit, cancellationToken);
            }
            else if (audit.Module == "Studio" && audit.Action == "STATUS_UPDATE")
            {
                await AddBookingStatusNotificationAsync(context, audit, cancellationToken);
            }
            else if (audit.Module == "Accounts")
            {
                await AddAccountChangeNotificationAsync(context, audit, cancellationToken);
            }
        }
    }

    private static async Task AddReservationStatusNotificationAsync(
        ApplicationDbContext context,
        AuditLog audit,
        CancellationToken cancellationToken)
    {
        var match = ReservationStatusPattern.Match(audit.Description);
        if (!match.Success || !int.TryParse(match.Groups["id"].Value, out var reservationId))
        {
            return;
        }

        var reservation = context.InstrumentReservations.Local
            .FirstOrDefault(item => item.Id == reservationId);
        var customerId = reservation?.CustomerId
            ?? await context.InstrumentReservations
                .Where(item => item.Id == reservationId)
                .Select(item => item.CustomerId)
                .SingleOrDefaultAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(customerId))
        {
            Add(context, customerId, "Reservation status updated",
                $"Your instrument reservation status is now {match.Groups["status"].Value}.",
                "Reservations",
                "View reservation",
                "/Reservations/Index");
        }
    }

    private static async Task AddBookingStatusNotificationAsync(
        ApplicationDbContext context,
        AuditLog audit,
        CancellationToken cancellationToken)
    {
        var match = BookingStatusPattern.Match(audit.Description);
        if (!match.Success || !int.TryParse(match.Groups["id"].Value, out var bookingId))
        {
            return;
        }

        var booking = context.StudioBookings.Local
            .FirstOrDefault(item => item.Id == bookingId);
        var customerId = booking?.CustomerId
            ?? await context.StudioBookings
                .Where(item => item.Id == bookingId)
                .Select(item => item.CustomerId)
                .SingleOrDefaultAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(customerId))
        {
            Add(context, customerId, "Studio booking status updated",
                $"Your studio booking status is now {match.Groups["status"].Value}.",
                "Bookings",
                "View booking",
                "/Account/MyBookings");
        }
    }

    private static async Task AddAccountChangeNotificationAsync(
        ApplicationDbContext context,
        AuditLog audit,
        CancellationToken cancellationToken)
    {
        var email = audit.Action switch
        {
            "ROLE_CHANGE" => CaptureEmail(RoleChangePattern, audit.Description),
            "SUSPEND_USER" or "ACTIVATE_USER" => CaptureEmail(AccountStatusPattern, audit.Description),
            "PROVISION_USER" => CaptureEmail(ProvisionPattern, audit.Description),
            _ => null
        };
        if (string.IsNullOrWhiteSpace(email))
        {
            return;
        }

        var userId = await context.Users
            .Where(user => user.Email == email)
            .Select(user => user.Id)
            .SingleOrDefaultAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return;
        }

        var title = audit.Action switch
        {
            "ROLE_CHANGE" => "Account role updated",
            "SUSPEND_USER" => "Account suspended",
            "ACTIVATE_USER" => "Account reactivated",
            "PROVISION_USER" => "Account created",
            _ => "Account updated"
        };
        Add(context, userId, title, audit.Description, "Accounts", "View account", "/Account/ProfileDetails");
    }

    private static string? CaptureEmail(Regex pattern, string description)
    {
        var match = pattern.Match(description);
        return match.Success ? match.Groups["email"].Value.Trim() : null;
    }

    private static async Task AddOperationsNotificationsAsync(
        ApplicationDbContext context,
        string title,
        string message,
        string category,
        string actionLabel,
        string actionUrl,
        CancellationToken cancellationToken)
    {
        var roleIds = await context.Roles
            .Where(role => role.Name == "Staff" || role.Name == "Manager")
            .Select(role => role.Id)
            .ToListAsync(cancellationToken);
        var userIds = await context.UserRoles
            .Where(userRole => roleIds.Contains(userRole.RoleId))
            .Select(userRole => userRole.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);

        foreach (var userId in userIds)
        {
            Add(context, userId, title, message, category, actionLabel, actionUrl);
        }
    }

    private static void Add(
        ApplicationDbContext context,
        string userId,
        string title,
        string message,
        string category,
        string actionLabel,
        string actionUrl)
    {
        if (!string.IsNullOrWhiteSpace(userId))
        {
            context.UserNotifications.Add(new UserNotification
            {
                UserId = userId,
                Title = title,
                Message = message.Length <= 1000 ? message : message[..997] + "...",
                Category = category,
                ActionLabel = actionLabel,
                ActionUrl = actionUrl,
                CreatedAt = DateTime.UtcNow
            });
        }
    }
}
