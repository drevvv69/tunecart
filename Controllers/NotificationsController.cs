using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuneCartASP.Data;
using TuneCartASP.Models;

namespace TuneCartASP.Controllers;

[Authorize]
public class NotificationsController : Controller
{
    private readonly ApplicationDbContext _context;

    public NotificationsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? filter, string? search)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        filter = string.IsNullOrWhiteSpace(filter) ? "All" : filter;
        if (filter is not ("All" or "Unread" or "Read"))
        {
            return BadRequest("Invalid notification filter.");
        }

        search = search?.Trim();
        if (search?.Length > 128)
        {
            return BadRequest("Notification search must be 128 characters or fewer.");
        }

        var query = _context.UserNotifications
            .AsNoTracking()
            .Where(notification => notification.UserId == userId);

        if (filter == "Unread")
        {
            query = query.Where(notification => !notification.IsRead);
        }
        else if (filter == "Read")
        {
            query = query.Where(notification => notification.IsRead);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(notification =>
                notification.Title.Contains(search)
                || notification.Message.Contains(search));
        }

        var unreadCount = await _context.UserNotifications
            .CountAsync(notification => notification.UserId == userId && !notification.IsRead);
        var notifications = await query
            .OrderByDescending(notification => notification.CreatedAt)
            .Take(100)
            .ToListAsync();

        return View(new NotificationsIndexViewModel
        {
            Notifications = notifications,
            Filter = filter,
            Search = search,
            UnreadCount = unreadCount
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead(int id, string? filter, string? search)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var notification = await _context.UserNotifications
            .FirstOrDefaultAsync(item => item.Id == id && item.UserId == userId);
        if (notification is null)
        {
            return NotFound();
        }

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index), new { filter, search });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead(string? filter, string? search)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var readAt = DateTime.UtcNow;
        await _context.UserNotifications
            .Where(notification => notification.UserId == userId && !notification.IsRead)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(notification => notification.IsRead, true)
                .SetProperty(notification => notification.ReadAt, readAt));

        return RedirectToAction(nameof(Index), new { filter, search });
    }
}
