using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuneCartASP.Data;
using TuneCartASP.Models;
using TuneCartASP.Services;

namespace TuneCartASP.Controllers;

public class CartController : Controller
{
    private static readonly HashSet<string> AllowedVariations =
    [
        "Standard / Solo",
        "Sunburst / Pro"
    ];

    private readonly ApplicationDbContext _context;
    private readonly GuestCartCookieService _guestCarts;

    public CartController(ApplicationDbContext context, GuestCartCookieService guestCarts)
    {
        _context = context;
        _guestCarts = guestCarts;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var customerId = GetCustomerId();
        var items = await GetCartItemsAsync(customerId);
        var cartIds = items.Select(item => item.Instrument.Id).ToHashSet();
        var recommendations = await _context.Instruments
            .AsNoTracking()
            .Where(item => !cartIds.Contains(item.Id)
                && (item.ListingMode == InstrumentListingModes.SaleOnly
                    || item.ListingMode == InstrumentListingModes.SaleAndRent))
            .OrderByDescending(item => item.DiscountPercent)
            .ThenBy(item => item.Name)
            .GroupBy(item => item.ImageUrl)
            .Select(group => group.First())
            .Take(12)
            .ToListAsync();
        var savedInstruments = customerId is null
            ? []
            : await _context.SavedInstruments
                .AsNoTracking()
                .Where(item => item.UserId == customerId)
                .Include(item => item.Instrument)
                .Where(item => item.Instrument != null)
                .Select(item => item.Instrument!)
                .OrderBy(item => item.Name)
                .ToListAsync();
        var now = DateTime.UtcNow;
        var availableVouchers = await _context.Vouchers
            .AsNoTracking()
            .Where(voucher => voucher.IsActive
                && (!voucher.StartsAt.HasValue || voucher.StartsAt <= now)
                && (!voucher.ExpiresAt.HasValue || voucher.ExpiresAt > now))
            .OrderBy(voucher => voucher.Scope)
            .ThenBy(voucher => voucher.Name)
            .ToListAsync();
        var appliedVoucherCode = customerId is null
            ? _guestCarts.Read(Request).VoucherCode
            : await _context.UserVouchers
                .AsNoTracking()
                .Where(item => item.UserId == customerId && item.IsApplied && item.RedeemedAt == null)
                .Select(item => item.Voucher!.Code)
                .FirstOrDefaultAsync() ?? string.Empty;

        return View(new CartViewModel
        {
            Items = items,
            RecommendedInstruments = recommendations,
            SavedInstruments = savedInstruments,
            AvailableVouchers = availableVouchers,
            AppliedVoucherCode = appliedVoucherCode
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddToCart(int instrumentId, int quantity)
    {
        var result = await AddInstrumentToCartAsync(instrumentId, quantity);
        if (result is not null)
        {
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                var errorMessage = TempData["Error"] as string ?? "The instrument could not be added to your cart.";
                return BadRequest(new { message = errorMessage });
            }

            return result;
        }

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        {
            return Ok(new { message = "The instrument was added to your cart." });
        }

        TempData["Success"] = "The instrument was added to your cart.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Add(int instrumentId, int quantity) => AddToCart(instrumentId, quantity);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateQuantity(int instrumentId, int delta)
    {
        if (instrumentId <= 0 || delta == 0)
        {
            TempData["Error"] = "Choose a valid quantity change.";
            return RedirectToAction(nameof(Index));
        }

        var instrument = await _context.Instruments
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == instrumentId);
        if (instrument is null)
        {
            return NotFound();
        }

        var customerId = GetCustomerId();
        if (customerId is null)
        {
            var state = _guestCarts.Read(Request);
            if (!state.Items.TryGetValue(instrumentId, out var item))
            {
                return RedirectToAction(nameof(Index));
            }

            if (instrument.StockQuantity <= 0)
            {
                state.Items.Remove(instrumentId);
                TempData["Error"] = "This instrument is no longer in stock.";
            }
            else
            {
                item.Quantity = Math.Clamp(item.Quantity + delta, 1, instrument.StockQuantity);
            }

            if (!_guestCarts.TryWrite(HttpContext, state))
            {
                TempData["Error"] = "Your guest cart is full. Sign in to keep more items in your cart.";
            }
            return RedirectToAction(nameof(Index));
        }

        var cartItem = await _context.CartItems
            .FirstOrDefaultAsync(item => item.UserId == customerId && item.InstrumentId == instrumentId);
        if (cartItem is null)
        {
            return RedirectToAction(nameof(Index));
        }

        if (instrument.StockQuantity <= 0)
        {
            _context.CartItems.Remove(cartItem);
            TempData["Error"] = "This instrument is no longer in stock.";
        }
        else
        {
            cartItem.Quantity = Math.Clamp(cartItem.Quantity + delta, 1, instrument.StockQuantity);
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int instrumentId)
    {
        await RemoveCartItemsAsync([instrumentId]);
        TempData["Success"] = "The item was removed from your cart.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveSelected(int[] selectedIds)
    {
        if (selectedIds is null || selectedIds.Length == 0)
        {
            return BadRequest();
        }

        await RemoveCartItemsAsync(selectedIds);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveInactive()
    {
        var customerId = GetCustomerId();
        if (customerId is null)
        {
            var state = _guestCarts.Read(Request);
            var ids = state.Items.Keys.ToArray();
            var inactiveIds = await _context.Instruments
                .AsNoTracking()
                .Where(item => ids.Contains(item.Id) && item.StockQuantity <= 0)
                .Select(item => item.Id)
                .ToListAsync();
            foreach (var id in inactiveIds)
            {
                state.Items.Remove(id);
            }
            _guestCarts.TryWrite(HttpContext, state);
        }
        else
        {
            var inactiveItems = await _context.CartItems
                .Where(item => item.UserId == customerId && item.Instrument!.StockQuantity <= 0)
                .ToListAsync();
            _context.CartItems.RemoveRange(inactiveItems);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Customer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MoveSelectedToSaved(int[] selectedIds)
    {
        if (selectedIds is null || selectedIds.Length == 0)
        {
            return BadRequest();
        }

        var customerId = GetCustomerId();
        if (customerId is null)
        {
            return Challenge();
        }

        var selected = selectedIds.Distinct().ToHashSet();
        var cartItems = await _context.CartItems
            .Where(item => item.UserId == customerId && selected.Contains(item.InstrumentId))
            .ToListAsync();
        if (cartItems.Count == 0)
        {
            return RedirectToAction(nameof(Index));
        }

        var savedIds = await _context.SavedInstruments
            .Where(item => item.UserId == customerId && selected.Contains(item.InstrumentId))
            .Select(item => item.InstrumentId)
            .ToHashSetAsync();
        foreach (var cartItem in cartItems)
        {
            if (!savedIds.Contains(cartItem.InstrumentId))
            {
                _context.SavedInstruments.Add(new SavedInstrument
                {
                    UserId = customerId,
                    InstrumentId = cartItem.InstrumentId,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        _context.CartItems.RemoveRange(cartItems);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Customer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MoveSavedToCart(int instrumentId)
    {
        var customerId = GetCustomerId();
        if (customerId is null)
        {
            return Challenge();
        }

        var savedItem = await _context.SavedInstruments
            .FirstOrDefaultAsync(item => item.UserId == customerId && item.InstrumentId == instrumentId);
        var instrument = await _context.Instruments.FindAsync(instrumentId);
        if (savedItem is null || instrument is null)
        {
            return RedirectToAction(nameof(Index));
        }
        if (instrument.StockQuantity <= 0)
        {
            TempData["Error"] = "This instrument is currently out of stock and cannot be moved to your cart.";
            return RedirectToAction(nameof(Index));
        }

        var cartItem = await _context.CartItems
            .FirstOrDefaultAsync(item => item.UserId == customerId && item.InstrumentId == instrumentId);
        if (cartItem is null)
        {
            _context.CartItems.Add(new CartItem
            {
                UserId = customerId,
                InstrumentId = instrumentId,
                Quantity = 1,
                UnitPriceAtAdd = instrument.Price
            });
        }
        else if (instrument.StockQuantity > 0)
        {
            cartItem.Quantity = Math.Min(cartItem.Quantity + 1, instrument.StockQuantity);
        }

        _context.SavedInstruments.Remove(savedItem);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = "Customer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveSavedInstrument(int instrumentId)
    {
        var customerId = GetCustomerId();
        if (customerId is null)
        {
            return Challenge();
        }

        var savedItem = await _context.SavedInstruments
            .FirstOrDefaultAsync(item => item.UserId == customerId && item.InstrumentId == instrumentId);
        if (savedItem is not null)
        {
            _context.SavedInstruments.Remove(savedItem);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateSelection(int[] selectedIds)
    {
        var selected = (selectedIds ?? []).ToHashSet();
        var customerId = GetCustomerId();
        if (customerId is null)
        {
            var state = _guestCarts.Read(Request);
            foreach (var (id, item) in state.Items)
            {
                item.IsSelected = selected.Contains(id);
            }
            return _guestCarts.TryWrite(HttpContext, state) ? NoContent() : StatusCode(413);
        }

        var cartItems = await _context.CartItems.Where(item => item.UserId == customerId).ToListAsync();
        foreach (var item in cartItems)
        {
            item.IsSelected = selected.Contains(item.InstrumentId);
        }
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateVariation(int instrumentId, string variation)
    {
        if (!AllowedVariations.Contains(variation))
        {
            return BadRequest();
        }

        var customerId = GetCustomerId();
        if (customerId is null)
        {
            var state = _guestCarts.Read(Request);
            if (!state.Items.TryGetValue(instrumentId, out var item))
            {
                return NotFound();
            }
            item.SelectedVariation = variation;
            return _guestCarts.TryWrite(HttpContext, state) ? NoContent() : StatusCode(413);
        }

        var cartItem = await _context.CartItems
            .FirstOrDefaultAsync(item => item.UserId == customerId && item.InstrumentId == instrumentId);
        if (cartItem is null)
        {
            return NotFound();
        }

        cartItem.SelectedVariation = variation;
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet]
    public async Task<IActionResult> GetRelated(int instrumentId, int take = 5)
    {
        var instrument = await _context.Instruments
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == instrumentId);
        if (instrument is null)
        {
            return NotFound();
        }

        var related = await _context.Instruments
            .AsNoTracking()
            .Where(item => item.Id != instrumentId
                && item.Category == instrument.Category
                && item.StockQuantity > 0
                && (item.ListingMode == InstrumentListingModes.SaleOnly
                    || item.ListingMode == InstrumentListingModes.SaleAndRent))
            .OrderBy(item => item.Name)
            .GroupBy(item => item.ImageUrl)
            .Select(group => group.First())
            .Take(Math.Clamp(take, 1, 5))
            .Select(item => new
            {
                item.Id,
                item.Name,
                item.Category,
                item.Price,
                item.ImageUrl
            })
            .ToListAsync();
        return Json(related);
    }

    [HttpGet]
    public async Task<IActionResult> GetAddOns(int take = 5)
    {
        var addOns = await _context.Instruments
            .AsNoTracking()
            .Where(item => item.StockQuantity > 0
                && item.Category == "Accessories"
                && (item.ImageUrl.StartsWith("/images/acc")
                    || item.ImageUrl.StartsWith("/images/stand")))
            .OrderBy(item => item.Name)
            .GroupBy(item => item.ImageUrl)
            .Select(group => group.First())
            .Take(Math.Clamp(take, 1, 5))
            .Select(item => new
            {
                item.Id,
                item.Name,
                item.Price,
                item.ImageUrl
            })
            .ToListAsync();
        return Json(addOns);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckoutSelected(int[] selectedIds, string? voucherCode)
    {
        var selected = (selectedIds ?? []).Distinct().ToHashSet();
        if (selected.Count == 0)
        {
            TempData["Error"] = "Select at least one item to proceed to checkout.";
            return RedirectToAction(nameof(Index));
        }

        var customerId = GetCustomerId();
        if (customerId is null)
        {
            var state = _guestCarts.Read(Request);
            var validIds = selected.Where(state.Items.ContainsKey).ToHashSet();
            if (validIds.Count == 0)
            {
                TempData["Error"] = "The selected items are no longer in your cart.";
                return RedirectToAction(nameof(Index));
            }

            foreach (var (id, item) in state.Items)
            {
                item.IsSelected = validIds.Contains(id);
            }

            var subtotal = await GetGuestSubtotalAsync(state, validIds);
            var voucherError = await ValidateVoucherAsync(voucherCode, subtotal);
            if (voucherError is not null)
            {
                _guestCarts.TryWrite(HttpContext, state);
                TempData["Error"] = voucherError;
                return RedirectToAction(nameof(Index));
            }

            state.VoucherCode = voucherCode?.Trim().ToUpperInvariant() ?? string.Empty;
            if (!_guestCarts.TryWrite(HttpContext, state))
            {
                TempData["Error"] = "Your guest cart is full. Sign in before proceeding to checkout.";
                return RedirectToAction(nameof(Index));
            }

            return RedirectToPage("/Account/Login", new
            {
                area = "Identity",
                returnUrl = Url.Action(nameof(Checkout), "Cart"),
                reason = "sign-in-required"
            });
        }

        var cartItems = await _context.CartItems
            .Include(item => item.Instrument)
            .Where(item => item.UserId == customerId)
            .ToListAsync();
        var validSelected = selected.Intersect(cartItems.Select(item => item.InstrumentId)).ToHashSet();
        if (validSelected.Count == 0)
        {
            TempData["Error"] = "The selected items are no longer in your cart.";
            return RedirectToAction(nameof(Index));
        }

        foreach (var item in cartItems)
        {
            item.IsSelected = validSelected.Contains(item.InstrumentId);
        }

        var selectedSubtotal = cartItems
            .Where(item => validSelected.Contains(item.InstrumentId) && item.Instrument is not null)
            .Sum(item => item.Instrument!.Price * item.Quantity);
        var userVoucherError = await ApplyUserVoucherAsync(customerId, voucherCode, selectedSubtotal);
        if (userVoucherError is not null)
        {
            await _context.SaveChangesAsync();
            TempData["Error"] = userVoucherError;
            return RedirectToAction(nameof(Index));
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Checkout));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BuyNow(int instrumentId, int quantity)
    {
        var validationResult = await ValidateInstrumentAsync(instrumentId, quantity);
        if (validationResult is not null)
        {
            return validationResult;
        }

        var instrument = await _context.Instruments
            .AsNoTracking()
            .FirstAsync(item => item.Id == instrumentId);
        var customerId = GetCustomerId();
        if (customerId is null)
        {
            var state = _guestCarts.Read(Request);
            foreach (var item in state.Items.Values)
            {
                item.IsSelected = false;
            }
            if (state.Items.TryGetValue(instrumentId, out var guestItem))
            {
                guestItem.Quantity = quantity;
                guestItem.IsSelected = true;
            }
            else
            {
                state.Items[instrumentId] = new GuestCartItem
                {
                    Quantity = quantity,
                    IsSelected = true,
                    UnitPriceAtAdd = instrument.Price
                };
            }

            if (!_guestCarts.TryWrite(HttpContext, state))
            {
                TempData["Error"] = "Your guest cart is full. Sign in to continue.";
                return RedirectToAction(nameof(Index));
            }

            return RedirectToPage("/Account/Login", new
            {
                area = "Identity",
                returnUrl = Url.Action(nameof(Checkout), "Cart"),
                reason = "sign-in-required"
            });
        }

        var cartItems = await _context.CartItems.Where(item => item.UserId == customerId).ToListAsync();
        foreach (var item in cartItems)
        {
            item.IsSelected = false;
        }

        var existingItem = cartItems.FirstOrDefault(item => item.InstrumentId == instrumentId);
        if (existingItem is null)
        {
            _context.CartItems.Add(new CartItem
            {
                UserId = customerId,
                InstrumentId = instrumentId,
                Quantity = quantity,
                IsSelected = true,
                UnitPriceAtAdd = instrument.Price
            });
        }
        else
        {
            existingItem.Quantity = quantity;
            existingItem.IsSelected = true;
        }
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Checkout));
    }

    [HttpGet]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Checkout()
    {
        var customerId = GetCustomerId();
        if (customerId is null)
        {
            return Challenge();
        }

        var selectedItems = await _context.CartItems
            .AsNoTracking()
            .Include(item => item.Instrument)
            .Where(item => item.UserId == customerId && item.IsSelected && item.Instrument != null)
            .OrderBy(item => item.Instrument!.Name)
            .ToListAsync();
        if (selectedItems.Count == 0)
        {
            TempData["Error"] = "Your checkout selection is empty.";
            return RedirectToAction(nameof(Index));
        }

        var userVoucher = await _context.UserVouchers
            .AsNoTracking()
            .Include(item => item.Voucher)
            .Where(item => item.UserId == customerId && item.IsApplied && item.RedeemedAt == null)
            .FirstOrDefaultAsync();
        var voucher = userVoucher?.Voucher;
        var subtotal = selectedItems.Sum(item => item.Instrument!.Price * item.Quantity);
        var voucherDiscount = voucher is null
            ? 0m
            : CalculateVoucherDiscount(voucher, subtotal);
        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == customerId);
        return View(new CheckoutViewModel
        {
            Items = selectedItems.Select(ToViewModel).ToList(),
            VoucherCode = voucher?.Code ?? string.Empty,
            VoucherName = voucher?.Name ?? string.Empty,
            VoucherDiscountType = voucher?.DiscountType ?? string.Empty,
            VoucherValue = voucher?.DiscountValue ?? 0m,
            VoucherMinimumSpend = voucher?.MinimumSpend ?? 0m,
            VoucherMaximumDiscount = voucher?.MaximumDiscount,
            VoucherDiscount = voucherDiscount,
            RecipientName = user?.FullName ?? string.Empty,
            MobileNumber = user?.PhoneNumber ?? string.Empty,
            Address = "Calapan City, Oriental Mindoro",
            IsStorePickup = true
        });
    }

    private async Task<IActionResult?> AddInstrumentToCartAsync(int instrumentId, int quantity)
    {
        var validationResult = await ValidateInstrumentAsync(instrumentId, quantity);
        if (validationResult is not null)
        {
            return validationResult;
        }

        var instrument = await _context.Instruments
            .AsNoTracking()
            .FirstAsync(item => item.Id == instrumentId);
        var customerId = GetCustomerId();
        if (customerId is null)
        {
            var state = _guestCarts.Read(Request);
            var existingQuantity = state.Items.GetValueOrDefault(instrumentId)?.Quantity ?? 0;
            if (existingQuantity + quantity > instrument.StockQuantity)
            {
                TempData["Error"] = $"Only {instrument.StockQuantity} of this instrument are currently available.";
                return RedirectToAction(nameof(Index));
            }

            if (state.Items.TryGetValue(instrumentId, out var item))
            {
                item.Quantity += quantity;
            }
            else
            {
                state.Items[instrumentId] = new GuestCartItem
                {
                    Quantity = quantity,
                    UnitPriceAtAdd = instrument.Price
                };
            }

            if (!_guestCarts.TryWrite(HttpContext, state))
            {
                TempData["Error"] = "Your guest cart is full. Sign in to keep more items in your cart.";
                return RedirectToAction(nameof(Index));
            }
            return null;
        }

        var cartItem = await _context.CartItems
            .FirstOrDefaultAsync(item => item.UserId == customerId && item.InstrumentId == instrumentId);
        var newQuantity = (cartItem?.Quantity ?? 0) + quantity;
        if (newQuantity > instrument.StockQuantity)
        {
            TempData["Error"] = $"Only {instrument.StockQuantity} of this instrument are currently available.";
            return RedirectToAction(nameof(Index));
        }

        if (cartItem is null)
        {
            _context.CartItems.Add(new CartItem
            {
                UserId = customerId,
                InstrumentId = instrumentId,
                Quantity = quantity,
                UnitPriceAtAdd = instrument.Price
            });
        }
        else
        {
            cartItem.Quantity = newQuantity;
        }

        await _context.SaveChangesAsync();
        return null;
    }

    private async Task<IActionResult?> ValidateInstrumentAsync(int instrumentId, int quantity)
    {
        if (instrumentId <= 0 || quantity <= 0)
        {
            TempData["Error"] = "Choose a valid instrument quantity.";
            return RedirectToAction("Index", "Instruments");
        }

        var instrument = await _context.Instruments
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == instrumentId);
        if (instrument is null)
        {
            return NotFound();
        }

        if (instrument.ListingMode == InstrumentListingModes.RentOnly
            || !InstrumentListingModes.IsValid(instrument.ListingMode))
        {
            TempData["Error"] = "This instrument is available for rental reservation only.";
            return RedirectToAction("Details", "Instruments", new { id = instrumentId, mode = "reserve" });
        }

        if (quantity > instrument.StockQuantity)
        {
            TempData["Error"] = $"Only {instrument.StockQuantity} of this instrument are currently available.";
            return RedirectToAction("Details", "Instruments", new { id = instrumentId });
        }

        return null;
    }

    private async Task<List<CartItemViewModel>> GetCartItemsAsync(string? customerId)
    {
        if (customerId is not null)
        {
            var cartItems = await _context.CartItems
                .AsNoTracking()
                .Include(item => item.Instrument)
                .Where(item => item.UserId == customerId && item.Instrument != null)
                .ToListAsync();
            return cartItems
                .Where(item => item.Instrument!.ListingMode == InstrumentListingModes.SaleOnly
                    || item.Instrument.ListingMode == InstrumentListingModes.SaleAndRent)
                .Select(item => ToViewModel(item))
                .OrderBy(item => item.Instrument.Name)
                .ToList();
        }

        var state = _guestCarts.Read(Request);
        var ids = state.Items.Keys.ToArray();
        var instruments = await _context.Instruments
            .AsNoTracking()
            .Where(item => ids.Contains(item.Id)
                && (item.ListingMode == InstrumentListingModes.SaleOnly
                    || item.ListingMode == InstrumentListingModes.SaleAndRent))
            .ToDictionaryAsync(item => item.Id);
        return state.Items
            .Where(pair => instruments.ContainsKey(pair.Key))
            .Select(pair => new CartItemViewModel
            {
                Instrument = instruments[pair.Key],
                Quantity = pair.Value.Quantity,
                SelectedVariation = pair.Value.SelectedVariation,
                IsSelected = pair.Value.IsSelected,
                UnitPriceAtAdd = pair.Value.UnitPriceAtAdd
            })
            .OrderBy(item => item.Instrument.Name)
            .ToList();
    }

    private async Task RemoveCartItemsAsync(IEnumerable<int> instrumentIds)
    {
        var ids = instrumentIds.Distinct().ToHashSet();
        var customerId = GetCustomerId();
        if (customerId is null)
        {
            var state = _guestCarts.Read(Request);
            foreach (var id in ids)
            {
                state.Items.Remove(id);
            }
            _guestCarts.TryWrite(HttpContext, state);
            return;
        }

        var cartItems = await _context.CartItems
            .Where(item => item.UserId == customerId && ids.Contains(item.InstrumentId))
            .ToListAsync();
        _context.CartItems.RemoveRange(cartItems);
        await _context.SaveChangesAsync();
    }

    private async Task<string?> ApplyUserVoucherAsync(string userId, string? code, decimal subtotal)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            var applied = await _context.UserVouchers
                .Where(item => item.UserId == userId && item.IsApplied)
                .ToListAsync();
            foreach (var item in applied)
            {
                item.IsApplied = false;
            }
            return null;
        }

        var normalizedCode = code.Trim().ToUpperInvariant();
        var voucher = await FindActiveVoucherAsync(normalizedCode);
        if (voucher is null)
        {
            return "That voucher is not available.";
        }
        if (subtotal < voucher.MinimumSpend)
        {
            return $"This voucher requires a minimum spend of ₱{voucher.MinimumSpend:N2}.";
        }

        var userVoucher = await _context.UserVouchers
            .FirstOrDefaultAsync(item => item.UserId == userId && item.VoucherId == voucher.Id);
        if (userVoucher?.RedeemedAt is not null)
        {
            return "You have already redeemed this voucher.";
        }

        var appliedVouchers = await _context.UserVouchers
            .Where(item => item.UserId == userId && item.IsApplied)
            .ToListAsync();
        foreach (var appliedVoucher in appliedVouchers)
        {
            appliedVoucher.IsApplied = false;
        }

        if (userVoucher is null)
        {
            userVoucher = new UserVoucher
            {
                UserId = userId,
                VoucherId = voucher.Id
            };
            _context.UserVouchers.Add(userVoucher);
        }

        userVoucher.IsApplied = true;
        userVoucher.AppliedAt = DateTime.UtcNow;
        return null;
    }

    private async Task<string?> ValidateVoucherAsync(string? code, decimal subtotal)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        var voucher = await FindActiveVoucherAsync(code.Trim().ToUpperInvariant());
        if (voucher is null)
        {
            return "That voucher is not available.";
        }
        return subtotal < voucher.MinimumSpend
            ? $"This voucher requires a minimum spend of ₱{voucher.MinimumSpend:N2}."
            : null;
    }

    private Task<Voucher?> FindActiveVoucherAsync(string code)
    {
        var now = DateTime.UtcNow;
        return _context.Vouchers.FirstOrDefaultAsync(voucher =>
            voucher.Code == code
            && voucher.IsActive
            && (!voucher.StartsAt.HasValue || voucher.StartsAt <= now)
            && (!voucher.ExpiresAt.HasValue || voucher.ExpiresAt > now));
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

    private async Task<decimal> GetGuestSubtotalAsync(GuestCartState state, HashSet<int> selectedIds)
    {
        var instruments = await _context.Instruments
            .AsNoTracking()
            .Where(item => selectedIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id);
        return selectedIds
            .Where(id => instruments.ContainsKey(id))
            .Sum(id => instruments[id].Price * state.Items[id].Quantity);
    }

    private static CartItemViewModel ToViewModel(CartItem item) => new()
    {
        Instrument = item.Instrument!,
        Quantity = item.Quantity,
        SelectedVariation = item.SelectedVariation,
        IsSelected = item.IsSelected,
        UnitPriceAtAdd = item.UnitPriceAtAdd
    };

    private string? GetCustomerId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier);
}
