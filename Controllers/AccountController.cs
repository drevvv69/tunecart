using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuneCartASP.Data;
using TuneCartASP.Models;

namespace TuneCartASP.Controllers;

[Authorize]
public class AccountController : Controller
{
    private readonly ApplicationDbContext _context;

    public AccountController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> MyBookings()
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(customerId))
        {
            return Challenge();
        }

        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == customerId);
        var model = new AccountBookingsViewModel
        {
            UserFullName = string.IsNullOrWhiteSpace(user?.FullName)
                ? User.Identity?.Name ?? "TuneCart Customer"
                : user.FullName,
            Email = user?.Email ?? User.Identity?.Name ?? string.Empty,
            PhoneNumber = user?.PhoneNumber ?? string.Empty,
            Sales = await _context.SalesTransactions
                .AsNoTracking()
                .Where(sale => sale.CustomerId == customerId)
                .Include(sale => sale.Items)
                .ThenInclude(item => item.Instrument)
                .OrderByDescending(sale => sale.TransactionDate)
                .ToListAsync(),
            StudioBookings = await _context.StudioBookings
                .AsNoTracking()
                .Where(booking => booking.CustomerId == customerId)
                .Include(booking => booking.StudioRoom)
                .OrderByDescending(booking => booking.BookingDate)
                .ToListAsync(),
            InstrumentReservations = await _context.InstrumentReservations
                .AsNoTracking()
                .Where(reservation => reservation.CustomerId == customerId)
                .Include(reservation => reservation.Instrument)
                .OrderByDescending(reservation => reservation.ReservationDate)
                .ToListAsync(),
            SavedInstruments = await _context.SavedInstruments
                .AsNoTracking()
                .Where(saved => saved.UserId == customerId)
                .Include(saved => saved.Instrument)
                .OrderByDescending(saved => saved.CreatedAt)
                .ToListAsync(),
            SavedStudios = await _context.SavedStudios
                .AsNoTracking()
                .Where(saved => saved.CustomerId == customerId)
                .Include(saved => saved.StudioRoom)
                .OrderByDescending(saved => saved.SavedAt)
                .ToListAsync()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> ProfileDetails()
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(customerId))
        {
            return Challenge();
        }

        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == customerId);
        if (user is null)
        {
            return NotFound();
        }

        return View(new ProfileDetailsViewModel
        {
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber,
            Email = user.Email ?? string.Empty
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProfileDetails(ProfileDetailsViewModel input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(customerId))
        {
            return Challenge();
        }

        var user = await _context.Users.FirstOrDefaultAsync(item => item.Id == customerId);
        if (user is null)
        {
            return NotFound();
        }

        user.FullName = input.FullName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(input.PhoneNumber)
            ? null
            : input.PhoneNumber.Trim();
        await _context.SaveChangesAsync();

        TempData["Success"] = "Your profile details were updated.";
        return RedirectToAction(nameof(MyBookings));
    }
}
