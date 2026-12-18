using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuneCartASP.Data;
using TuneCartASP.Models;

namespace TuneCartASP.Controllers;

[Authorize(Roles = "Customer")]
public class ReservationsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ReservationsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(customerId))
        {
            return Challenge();
        }

        var reservations = await _context.InstrumentReservations
            .AsNoTracking()
            .Where(item => item.CustomerId == customerId)
            .Include(item => item.Instrument)
            .OrderByDescending(item => item.ReservationDate)
            .ToListAsync();

        return View(reservations);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        int instrumentId,
        DateTime pickupDate,
        DateTime returnDate,
        string? notes)
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(customerId))
        {
            return Challenge();
        }

        if (pickupDate.Date < DateTime.Today || returnDate.Date < pickupDate.Date)
        {
            TempData["Error"] = "Choose a pickup date today or later and a return date on or after pickup.";
            return RedirectToAction("Details", "Instruments", new { id = instrumentId, mode = "reserve" });
        }

        if (notes?.Length > 500)
        {
            TempData["Error"] = "Reservation notes must be 500 characters or fewer.";
            return RedirectToAction("Details", "Instruments", new { id = instrumentId, mode = "reserve" });
        }

        var instrument = await _context.Instruments.FindAsync(instrumentId);
        if (instrument is null)
        {
            TempData["Error"] = "This instrument is no longer available for reservation.";
            return RedirectToAction("Index", "Instruments");
        }

        if (instrument.ListingMode == InstrumentListingModes.SaleOnly
            || !InstrumentListingModes.IsValid(instrument.ListingMode))
        {
            TempData["Error"] = "This instrument is listed for sale only.";
            return RedirectToAction("Details", "Instruments", new { id = instrumentId });
        }

        if (instrument.DailyRentalRate is null or <= 0)
        {
            TempData["Error"] = "A rental rate is not available for this instrument. Please contact the store.";
            return RedirectToAction("Details", "Instruments", new { id = instrumentId, mode = "reserve" });
        }

        if (instrument.StockQuantity <= 0)
        {
            TempData["Error"] = "This instrument is currently out of stock.";
            return RedirectToAction("Details", "Instruments", new { id = instrumentId, mode = "reserve" });
        }

        var overlappingReservations = await _context.InstrumentReservations
            .CountAsync(item => item.InstrumentId == instrumentId
                && (item.Status == "Pending" || item.Status == "Approved")
                && item.PickupDate.HasValue
                && item.ReturnDate.HasValue
                && item.PickupDate.Value <= returnDate.Date
                && item.ReturnDate.Value >= pickupDate.Date);
        if (overlappingReservations >= instrument.StockQuantity)
        {
            TempData["Error"] = "No units are available for the selected rental dates.";
            return RedirectToAction("Details", "Instruments", new { id = instrumentId, mode = "reserve" });
        }

        var rentalDays = (returnDate.Date - pickupDate.Date).Days + 1;
        var reservation = new InstrumentReservation
        {
            InstrumentId = instrument.Id,
            CustomerId = customerId,
            ReservationDate = DateTime.UtcNow,
            PickupDate = pickupDate.Date,
            ReturnDate = returnDate.Date,
            TotalFee = instrument.DailyRentalRate.Value * rentalDays,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            Status = "Pending"
        };
        _context.InstrumentReservations.Add(reservation);
        _context.AuditLogs.Add(new AuditLog
        {
            UserId = customerId,
            UserEmail = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? customerId,
            UserRole = "Customer",
            Module = "Reservations",
            Action = "RESERVATION_REQUEST",
            Description = $"Requested instrument reservation for '{instrument.Name}' from {pickupDate:d} to {returnDate:d} ({rentalDays} day(s), ₱{reservation.TotalFee:N2})."
        });
        await _context.SaveChangesAsync();

        TempData["Success"] = "Your reservation request has been received.";
        return RedirectToAction(nameof(Index));
    }
}
