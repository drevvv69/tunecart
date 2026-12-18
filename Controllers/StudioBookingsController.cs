using System.Security.Claims;
using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuneCartASP.Data;
using TuneCartASP.Models;

namespace TuneCartASP.Controllers;

public class StudioBookingsController : Controller
{
    private static readonly HashSet<string> AllowedTimeSlots =
    [
        "9:00 - 10:00 AM", "10:00 - 11:00 AM", "11:00 - 12:00 PM",
        "1:00 - 2:00 PM", "2:00 - 3:00 PM", "3:00 - 4:00 PM",
        "4:00 - 5:00 PM", "5:00 - 6:00 PM", "6:00 - 7:00 PM",
        "7:00 - 8:00 PM"
    ];

    private readonly ApplicationDbContext _context;

    public StudioBookingsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public IActionResult Index() => RedirectToAction(nameof(Book));

    [HttpGet]
    public async Task<IActionResult> Create(DateTime? date, int? studioId)
    {
        if (studioId.HasValue)
        {
            return RedirectToAction(nameof(Book), new { studioId = studioId.Value, date });
        }

        var rooms = await _context.StudioRooms
            .AsNoTracking()
            .OrderBy(room => room.Id)
            .Take(6)
            .ToListAsync();
        return View(StudioShowcaseFactory.Create(rooms));
    }

    [HttpGet]
    public async Task<IActionResult> Book(int? studioId, DateTime? date)
    {
        if (!studioId.HasValue)
        {
            return RedirectToAction(nameof(Create), new { date });
        }

        var studio = await PrepareBookingPageAsync(studioId.Value);
        if (studio is null)
        {
            return NotFound();
        }

        var bookingDate = date?.Date >= DateTime.Today ? date.Value.Date : DateTime.Today.AddDays(1);
        return View(new StudioBookingInputModel
        {
            BookingDate = bookingDate,
            StudioRoomId = studioId.Value
        });
    }

    private async Task<StudioShowcaseViewModel?> PrepareBookingPageAsync(int studioId)
    {
        var rooms = await _context.StudioRooms
            .AsNoTracking()
            .OrderBy(room => room.Id)
            .ToListAsync();
        var showcases = StudioShowcaseFactory.Create(rooms);
        var studio = showcases
            .FirstOrDefault(item => item.Room.Id == studioId);
        if (studio is null)
        {
            return null;
        }

        ViewBag.StudioShowcase = studio;
        ViewBag.SimilarStudios = showcases
            .Where(item => item.Room.Id != studioId)
            .Take(3)
            .ToList();
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        ViewBag.SavedStudioIds = string.IsNullOrWhiteSpace(customerId)
            ? new HashSet<int>()
            : await _context.SavedStudios
                .AsNoTracking()
                .Where(saved => saved.CustomerId == customerId)
                .Select(saved => saved.StudioRoomId)
                .ToHashSetAsync();
        return studio;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleWishlist(int studioRoomId)
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(customerId))
        {
            return Unauthorized();
        }

        var savedStudio = await _context.SavedStudios
            .FirstOrDefaultAsync(saved =>
                saved.CustomerId == customerId &&
                saved.StudioRoomId == studioRoomId);

        if (savedStudio is not null)
        {
            _context.SavedStudios.Remove(savedStudio);
            await _context.SaveChangesAsync();
            return Json(new { saved = false, message = "Studio removed from your wishlist." });
        }

        if (!await _context.StudioRooms.AnyAsync(room => room.Id == studioRoomId))
        {
            return NotFound();
        }

        _context.SavedStudios.Add(new SavedStudio
        {
            CustomerId = customerId,
            StudioRoomId = studioRoomId,
            SavedAt = DateTime.UtcNow
        });
        await _context.SaveChangesAsync();
        return Json(new { saved = true, message = "Studio added to your wishlist." });
    }

    [HttpGet]
    public async Task<IActionResult> GetBookedSlots(int roomId, DateTime date)
    {
        if (roomId <= 0 || date == default)
        {
            return BadRequest();
        }

        if (!await _context.StudioRooms.AnyAsync(room => room.Id == roomId))
        {
            return Json(Array.Empty<string>());
        }

        var dayStart = date.Date;
        var dayEnd = dayStart.AddDays(1);

        var bookedSlots = await _context.StudioBookings
            .Where(booking => booking.StudioRoomId == roomId
                           && booking.BookingDate >= dayStart
                           && booking.BookingDate < dayEnd
                           && (booking.Status == "Pending" || booking.Status == "Confirmed"))
            .Select(booking => booking.TimeSlot)
            .ToListAsync();

        return Json(bookedSlots);
    }

    [HttpPost]
    [Authorize(Roles = "Customer")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Create(StudioBookingInputModel input)
    {
        return SaveBookingAsync(input);
    }

    [HttpPost]
    [Authorize(Roles = "Customer")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> ConfirmBooking(StudioBookingInputModel input)
    {
        return SaveBookingAsync(input);
    }

    private async Task<IActionResult> SaveBookingAsync(StudioBookingInputModel input)
    {
        var bookingDate = input.BookingDate.GetValueOrDefault();
        if (!input.BookingDate.HasValue || bookingDate == default)
        {
            ModelState.AddModelError(nameof(input.BookingDate), "Choose a valid session date.");
        }
        else if (bookingDate.Date < DateTime.Today)
        {
            ModelState.AddModelError(nameof(input.BookingDate), "Choose today or a future date.");
        }

        var timeSlot = input.TimeSlot ?? string.Empty;
        if (!AllowedTimeSlots.Contains(timeSlot))
        {
            ModelState.AddModelError(nameof(input.TimeSlot), "Choose an available time slot.");
        }

        if (!ModelState.IsValid)
        {
            if (!input.BookingDate.HasValue || bookingDate == default)
            {
                input.BookingDate = null;
                ModelState.Remove(nameof(input.BookingDate));
                ModelState.AddModelError(nameof(input.BookingDate), "Choose a valid session date.");
            }

            var studio = await PrepareBookingPageAsync(input.StudioRoomId);
            if (studio is null)
            {
                TempData["Error"] = "The selected studio room could not be found.";
                return RedirectToAction(nameof(Create));
            }

            return View("Book", input);
        }

        var room = await _context.StudioRooms.FindAsync(input.StudioRoomId);
        if (room is null)
        {
            TempData["Error"] = "The selected studio room could not be found.";
            return RedirectToAction(nameof(Create));
        }

        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(customerId))
        {
            return Challenge();
        }

        var dayStart = bookingDate.Date;
        var dayEnd = dayStart.AddDays(1);
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var isConflict = await _context.StudioBookings.AnyAsync(booking =>
            booking.StudioRoomId == input.StudioRoomId
            && booking.BookingDate >= dayStart
            && booking.BookingDate < dayEnd
            && booking.TimeSlot == timeSlot
            && (booking.Status == "Pending" || booking.Status == "Confirmed"));

        if (isConflict)
        {
            await transaction.RollbackAsync();
            TempData["Error"] = "That time slot was just booked. Please select another slot.";
            return RedirectToAction(nameof(Book), new { studioId = room.Id, date = bookingDate.Date });
        }

        var booking = new StudioBooking
        {
            StudioRoomId = room.Id,
            BookingDate = dayStart,
            CustomerId = customerId,
            TimeSlot = timeSlot,
            Notes = input.Notes?.Trim(),
            ReferenceCode = $"STU-{Guid.NewGuid():N}",
            TotalFee = room.HourlyRate,
            Status = "Pending"
        };
        _context.StudioBookings.Add(booking);
        _context.AuditLogs.Add(new AuditLog
        {
            UserId = customerId,
            UserEmail = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? customerId,
            UserRole = "Customer",
            Module = "Studio",
            Action = "BOOKING_REQUEST",
            Description = $"Requested studio booking {booking.ReferenceCode} for room '{room.Name}' on {dayStart:d} at {booking.TimeSlot} (₱{booking.TotalFee:N2})."
        });
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Success"] = "Your studio booking request has been received.";
        return RedirectToAction(nameof(Book), new { studioId = room.Id, date = booking.BookingDate.Date });
    }
}
