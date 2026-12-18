using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;
using TuneCartASP.Data;
using TuneCartASP.Models;

namespace TuneCartASP.Controllers
{
    [Authorize(Policy = "OperationsAccess")]
    public class StaffController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public StaffController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Staff/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            ViewBag.Instruments = await _context.Instruments
                .Where(instrument => instrument.StockQuantity > 0
                    && (instrument.ListingMode == InstrumentListingModes.SaleOnly
                        || instrument.ListingMode == InstrumentListingModes.SaleAndRent))
                .OrderBy(instrument => instrument.Name)
                .ToListAsync();
            var reservations = await _context.InstrumentReservations
                .Include(r => r.Instrument)
                .OrderByDescending(r => r.Id)
                .Take(30)
                .ToListAsync();
            var bookings = await _context.StudioBookings
                .Include(b => b.StudioRoom)
                .OrderByDescending(b => b.Id)
                .Take(30)
                .ToListAsync();

            var customerIds = reservations.Select(item => item.CustomerId)
                .Concat(bookings.Select(item => item.CustomerId))
                .Where(id => id != "WALK-IN")
                .Distinct()
                .ToArray();
            var customers = await _userManager.Users
                .Where(user => customerIds.Contains(user.Id))
                .Select(user => new { user.Id, user.FullName, user.Email })
                .ToListAsync();

            ViewBag.AvailableInstrumentUnits = await _context.Instruments
                .Where(instrument => instrument.StockQuantity > 0
                    && (instrument.ListingMode == InstrumentListingModes.SaleOnly
                        || instrument.ListingMode == InstrumentListingModes.SaleAndRent))
                .SumAsync(instrument => (int?)instrument.StockQuantity) ?? 0;
            ViewBag.ActiveReservationCount = await _context.InstrumentReservations.CountAsync(item =>
                item.Status == "Pending" || item.Status == "Approved");
            ViewBag.UpcomingStudioSessionCount = await _context.StudioBookings.CountAsync(item =>
                (item.Status == "Pending" || item.Status == "Confirmed")
                && item.BookingDate >= DateTime.Today);
            ViewBag.Reservations = reservations;
            ViewBag.StudioBookings = bookings;
            ViewBag.CustomerNames = customers.ToDictionary(
                user => user.Id,
                user => string.IsNullOrWhiteSpace(user.FullName) ? user.Email ?? "Customer" : user.FullName);
            return View();
        }

        // POST: /Staff/RecordWalkInSale
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecordWalkInSale(
            int instrumentId,
            int quantity,
            string customerName)
        {
            if (quantity <= 0 || string.IsNullOrWhiteSpace(customerName) || customerName.Length > 256)
            {
                TempData["Error"] = "Enter a customer name and a valid quantity.";
                return RedirectToAction(nameof(Dashboard));
            }

            var instrument = await _context.Instruments
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == instrumentId);
            if (instrument is null || instrument.StockQuantity < quantity)
            {
                TempData["Error"] = "Insufficient stock or invalid instrument.";
                return RedirectToAction(nameof(Dashboard));
            }

            if (instrument.ListingMode == InstrumentListingModes.RentOnly
                || !InstrumentListingModes.IsValid(instrument.ListingMode))
            {
                TempData["Error"] = "This instrument is rental-only and cannot be sold through POS.";
                return RedirectToAction(nameof(Dashboard));
            }

            var totalAmount = instrument.Price * quantity;
            await using var transactionScope = await _context.Database.BeginTransactionAsync();
            var updatedRows = await _context.Instruments
                .Where(item => item.Id == instrumentId
                    && item.StockQuantity >= quantity
                    && (item.ListingMode == InstrumentListingModes.SaleOnly
                        || item.ListingMode == InstrumentListingModes.SaleAndRent))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(item => item.StockQuantity, item => item.StockQuantity - quantity));
            if (updatedRows == 0)
            {
                await transactionScope.RollbackAsync();
                TempData["Error"] = "Insufficient stock or invalid instrument.";
                return RedirectToAction(nameof(Dashboard));
            }

            var remainingStock = await _context.Instruments
                .AsNoTracking()
                .Where(item => item.Id == instrumentId)
                .Select(item => item.StockQuantity)
                .SingleAsync();
            var sale = new SalesTransaction
            {
                CustomerId = "WALK-IN",
                InvoiceNumber = $"POS-{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}",
                TransactionDate = DateTime.UtcNow,
                TotalAmount = totalAmount,
                Items =
                [
                    new SalesItem
                    {
                        InstrumentId = instrument.Id,
                        Quantity = quantity,
                        UnitPrice = instrument.Price
                    }
                ]
            };
            _context.SalesTransactions.Add(sale);
            await AddAuditLogAsync(
                "Sales",
                "POS_SALE",
                $"Sold {quantity}x {instrument.Name} (₱{totalAmount:N2}) to {customerName.Trim()}. Remaining stock: {remainingStock}.");

            await _context.SaveChangesAsync();
            await transactionScope.CommitAsync();
            TempData["Success"] = $"Recorded POS sale for {quantity}x {instrument.Name}.";
            return RedirectToAction("Invoice", "Sales", new { id = sale.Id });
        }

        // POST: /Staff/UpdateReservationStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateReservationStatus(int id, string status)
        {
            if (!new[] { "Approved", "Completed", "Cancelled" }.Contains(status, StringComparer.Ordinal))
            {
                TempData["Error"] = "Choose a valid reservation status.";
                return RedirectToAction(nameof(Dashboard));
            }

            var reservation = await _context.InstrumentReservations.FindAsync(id);
            if (reservation != null)
            {
                reservation.Status = status;
                await AddAuditLogAsync(
                    "Reservations",
                    "STATUS_UPDATE",
                    $"Updated Instrument Reservation #{id} status to '{status}'.");
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Dashboard));
        }

        // POST: /Staff/UpdateBookingStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateBookingStatus(int id, string status)
        {
            if (!new[] { "Confirmed", "Completed", "Cancelled" }.Contains(status, StringComparer.Ordinal))
            {
                TempData["Error"] = "Choose a valid studio booking status.";
                return RedirectToAction(nameof(Dashboard));
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var booking = await _context.StudioBookings.FirstOrDefaultAsync(item => item.Id == id);
            if (booking != null)
            {
                if (status == "Confirmed")
                {
                    var dayStart = booking.BookingDate.Date;
                    var dayEnd = dayStart.AddDays(1);
                    var hasConflict = await _context.StudioBookings.AnyAsync(item =>
                        item.Id != booking.Id
                        && item.StudioRoomId == booking.StudioRoomId
                        && item.BookingDate >= dayStart
                        && item.BookingDate < dayEnd
                        && item.TimeSlot == booking.TimeSlot
                        && (item.Status == "Pending" || item.Status == "Confirmed"));
                    if (hasConflict)
                    {
                        await transaction.RollbackAsync();
                        TempData["Error"] = "Another active booking already uses this studio and time slot.";
                        return RedirectToAction(nameof(Dashboard));
                    }
                }

                booking.Status = status;
                await AddAuditLogAsync(
                    "Studio",
                    "STATUS_UPDATE",
                    $"Updated Studio Booking #{id} status to '{status}'.");
                await _context.SaveChangesAsync();
            }
            await transaction.CommitAsync();
            return RedirectToAction(nameof(Dashboard));
        }

        private async Task AddAuditLogAsync(string module, string action, string description)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null)
            {
                throw new InvalidOperationException("The signed-in staff account could not be loaded.");
            }

            var roles = await _userManager.GetRolesAsync(user);
            _context.AuditLogs.Add(new AuditLog
            {
                UserId = user.Id,
                UserEmail = user.Email ?? user.UserName ?? "Unknown",
                UserRole = roles.FirstOrDefault(role => role is "Staff" or "Manager") ?? "Staff",
                Module = module,
                Action = action,
                Description = description
            });
        }
    }
}