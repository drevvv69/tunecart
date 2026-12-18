using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuneCartASP.Data;
using TuneCartASP.Models;

namespace TuneCartASP.Controllers;

public class SalesController : Controller
{
    private readonly ApplicationDbContext _context;

    public SalesController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpPost]
    [Authorize(Roles = "Customer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(CheckoutInputModel input)
    {
        if (input.RequestBirInvoice
            && (string.IsNullOrWhiteSpace(input.RegisteredName) || string.IsNullOrWhiteSpace(input.Tin)))
        {
            ModelState.AddModelError(nameof(input.RegisteredName), "Registered Name and TIN are required for a BIR E-Invoice.");
        }

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Review the required checkout fields and try again.";
            return RedirectToAction("Checkout", "Cart");
        }

        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(customerId))
        {
            return Challenge();
        }

        var checkoutItems = await _context.CartItems
            .Include(item => item.Instrument)
            .Where(item => item.UserId == customerId && item.IsSelected)
            .ToListAsync();
        if (checkoutItems.Count == 0)
        {
            TempData["Error"] = "Your checkout selection is empty.";
            return RedirectToAction("Index", "Cart");
        }

        var unavailableItem = checkoutItems.FirstOrDefault(item =>
            item.Instrument is null
            || item.Instrument.StockQuantity < item.Quantity
            || item.Instrument.ListingMode == InstrumentListingModes.RentOnly
            || !InstrumentListingModes.IsValid(item.Instrument.ListingMode));
        if (unavailableItem is not null)
        {
            TempData["Error"] = "An item in your checkout is no longer available or has insufficient stock.";
            return RedirectToAction("Checkout", "Cart");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        foreach (var item in checkoutItems)
        {
            var updatedRows = await _context.Instruments
                .Where(instrument => instrument.Id == item.InstrumentId
                    && instrument.StockQuantity >= item.Quantity
                    && (instrument.ListingMode == InstrumentListingModes.SaleOnly
                        || instrument.ListingMode == InstrumentListingModes.SaleAndRent))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(instrument => instrument.StockQuantity,
                        instrument => instrument.StockQuantity - item.Quantity));
            if (updatedRows == 0)
            {
                await transaction.RollbackAsync();
                TempData["Error"] = "An item changed its stock while your order was being processed.";
                return RedirectToAction("Checkout", "Cart");
            }
        }

        var merchandiseSubtotal = checkoutItems.Sum(item =>
            item.Instrument!.Price * item.Quantity);
        var userVoucher = await _context.UserVouchers
            .Include(item => item.Voucher)
            .Where(item => item.UserId == customerId && item.IsApplied && item.RedeemedAt == null)
            .FirstOrDefaultAsync();
        var voucher = userVoucher?.Voucher;
        var now = DateTime.UtcNow;
        if (voucher is not null
            && (!voucher.IsActive
                || voucher.StartsAt > now
                || voucher.ExpiresAt <= now))
        {
            await transaction.RollbackAsync();
            TempData["Error"] = "The applied voucher is no longer available. Review your cart and choose another voucher.";
            return RedirectToAction("Index", "Cart");
        }

        if (voucher is not null
            && merchandiseSubtotal < voucher.MinimumSpend)
        {
            await transaction.RollbackAsync();
            TempData["Error"] = $"This voucher requires a minimum spend of ₱{voucher.MinimumSpend:N2}.";
            return RedirectToAction("Checkout", "Cart");
        }

        var protectionAmount = input.ProtectionEnabled ? 150 : 0;
        var shippingAmount = input.FulfillmentMethod == "Store Pickup" ? 0 : 58;
        if (voucher?.DiscountType == VoucherDiscountTypes.FreeShipping)
        {
            shippingAmount = 0;
        }
        var voucherDiscount = voucher is null ? 0m : CalculateVoucherDiscount(voucher, merchandiseSubtotal);
        var sale = new SalesTransaction
        {
            InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}",
            CustomerId = customerId,
            TotalAmount = Math.Max(0m, merchandiseSubtotal + protectionAmount + shippingAmount - voucherDiscount),
            TransactionDate = DateTime.UtcNow,
            PaymentMethod = input.PaymentMethod,
            FulfillmentMethod = input.FulfillmentMethod,
            Status = "Completed",
            ProtectionAmount = protectionAmount,
            ShippingAmount = shippingAmount,
            RecipientName = input.RecipientName.Trim(),
            MobileNumber = input.MobileNumber.Trim(),
            Address = input.Address.Trim(),
            StoreMessage = input.MessageForStore?.Trim() ?? string.Empty,
            RequestBirInvoice = input.RequestBirInvoice,
            RegisteredName = input.RequestBirInvoice ? input.RegisteredName?.Trim() ?? string.Empty : string.Empty,
            Tin = input.RequestBirInvoice ? input.Tin?.Trim() ?? string.Empty : string.Empty,
            VoucherCode = voucher?.Code ?? string.Empty,
            VoucherDiscount = voucherDiscount,
            Items = checkoutItems.Select(item => new SalesItem
            {
                InstrumentId = item.InstrumentId,
                Quantity = item.Quantity,
                UnitPrice = item.Instrument!.Price
            }).ToList()
        };

        _context.SalesTransactions.Add(sale);
        if (userVoucher is not null)
        {
            userVoucher.IsApplied = false;
            userVoucher.RedeemedAt = DateTime.UtcNow;
            userVoucher.SalesTransaction = sale;
        }
        _context.CartItems.RemoveRange(checkoutItems);
        _context.AuditLogs.Add(new AuditLog
        {
            UserId = customerId,
            UserEmail = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? customerId,
            UserRole = "Customer",
            Module = "Sales",
            Action = "ONLINE_ORDER",
            Description = $"Placed online order {sale.InvoiceNumber} for ₱{sale.TotalAmount:N2} via {sale.PaymentMethod}."
        });
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Success"] = $"Your order {sale.InvoiceNumber} was placed successfully.";
        return RedirectToAction("MyBookings", "Account");
    }

    [HttpPost]
    [Authorize(Roles = "Customer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteSale(int instrumentId, int quantity, bool fromCart = false)
    {
        if (quantity <= 0)
        {
            TempData["Error"] = "Quantity must be greater than zero.";
            return RedirectToAction("Index", "Instruments");
        }

        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(customerId))
        {
            return Challenge();
        }

        var instrument = await _context.Instruments
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == instrumentId);

        if (instrument is null || instrument.StockQuantity < quantity)
        {
            TempData["Error"] = "Insufficient stock available for this instrument.";
            return RedirectToAction("Index", "Instruments");
        }

        if (instrument.ListingMode == InstrumentListingModes.RentOnly
            || !InstrumentListingModes.IsValid(instrument.ListingMode))
        {
            TempData["Error"] = "This instrument is available for rental reservation only.";
            return RedirectToAction("Details", "Instruments", new { id = instrumentId, mode = "reserve" });
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        var updatedRows = await _context.Instruments
            .Where(item => item.Id == instrumentId
                && item.StockQuantity >= quantity
                && (item.ListingMode == InstrumentListingModes.SaleOnly
                    || item.ListingMode == InstrumentListingModes.SaleAndRent))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.StockQuantity, item => item.StockQuantity - quantity));

        if (updatedRows == 0)
        {
            await transaction.RollbackAsync();
            TempData["Error"] = "Insufficient stock available for this instrument.";
            return RedirectToAction("Index", "Instruments");
        }

        var sale = new SalesTransaction
        {
            InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}",
            CustomerId = customerId,
            TotalAmount = instrument.Price * quantity,
            TransactionDate = DateTime.UtcNow,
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
        if (fromCart)
        {
            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(item => item.UserId == customerId && item.InstrumentId == instrumentId);
            if (cartItem is not null)
            {
                if (cartItem.Quantity <= quantity)
                {
                    _context.CartItems.Remove(cartItem);
                }
                else
                {
                    cartItem.Quantity -= quantity;
                }
            }
        }
        _context.AuditLogs.Add(new AuditLog
        {
            UserId = customerId,
            UserEmail = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? customerId,
            UserRole = "Customer",
            Module = "Sales",
            Action = "CUSTOMER_SALE",
            Description = $"Completed purchase {sale.InvoiceNumber} for {quantity}x '{instrument.Name}' (₱{sale.TotalAmount:N2})."
        });
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Success"] = "Your purchase was completed.";
        return RedirectToAction(nameof(Invoice), new { id = sale.Id });
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Invoice(int id)
    {
        var sale = await _context.SalesTransactions
            .AsNoTracking()
            .Include(item => item.Items)
            .ThenInclude(item => item.Instrument)
            .FirstOrDefaultAsync(item => item.Id == id);
        if (sale is null)
        {
            return NotFound();
        }

        var isStaff = User.IsInRole("Staff") || User.IsInRole("Manager");
        var isCustomerOwner = User.IsInRole("Customer")
            && sale.CustomerId == User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!isStaff && !isCustomerOwner)
        {
            return Forbid();
        }

        return View(sale);
    }

    private static decimal CalculateVoucherDiscount(Voucher voucher, decimal subtotal) =>
        voucher.DiscountType switch
        {
            VoucherDiscountTypes.Fixed => Math.Min(voucher.DiscountValue, subtotal),
            VoucherDiscountTypes.Percent => Math.Min(
                subtotal * voucher.DiscountValue / 100m,
                voucher.MaximumDiscount ?? decimal.MaxValue),
            VoucherDiscountTypes.FreeShipping => 0m,
            _ => 0m
        };
}
