using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using TuneCartASP.Data;
using TuneCartASP.Models;

namespace TuneCartASP.Services;

public sealed class GuestCartCookieService
{
    private const string CookieName = "TuneCart.GuestCart";
    private const int MaximumCookieBytes = 3800;
    private readonly IDataProtector _protector;
    private readonly ILogger<GuestCartCookieService> _logger;

    public GuestCartCookieService(
        IDataProtectionProvider dataProtectionProvider,
        ILogger<GuestCartCookieService> logger)
    {
        _protector = dataProtectionProvider.CreateProtector("TuneCart.GuestCart.v1");
        _logger = logger;
    }

    public GuestCartState Read(HttpRequest request)
    {
        if (!request.Cookies.TryGetValue(CookieName, out var protectedValue)
            || string.IsNullOrWhiteSpace(protectedValue))
        {
            return new GuestCartState();
        }

        try
        {
            return JsonSerializer.Deserialize<GuestCartState>(_protector.Unprotect(protectedValue))
                ?? new GuestCartState();
        }
        catch (Exception exception) when (exception is CryptographicException or JsonException)
        {
            _logger.LogWarning(exception, "Ignoring an unreadable guest cart cookie.");
            return new GuestCartState();
        }
    }

    public bool TryWrite(HttpContext context, GuestCartState state)
    {
        var protectedValue = _protector.Protect(JsonSerializer.Serialize(state));
        if (Encoding.UTF8.GetByteCount(protectedValue) > MaximumCookieBytes)
        {
            return false;
        }

        context.Response.Cookies.Append(CookieName, protectedValue, new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = context.Request.IsHttps,
            Path = "/",
            Expires = DateTimeOffset.UtcNow.AddDays(30)
        });
        return true;
    }

    public void Clear(HttpContext context)
    {
        context.Response.Cookies.Delete(CookieName, new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = context.Request.IsHttps,
            Path = "/"
        });
    }

    public async Task MergeIntoUserAsync(
        HttpContext httpContext,
        ApplicationDbContext dbContext,
        string userId)
    {
        var state = Read(httpContext.Request);
        if (state.Items.Count == 0 && string.IsNullOrWhiteSpace(state.VoucherCode))
        {
            Clear(httpContext);
            return;
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync();
        var instrumentIds = state.Items.Keys.Where(id => id > 0).ToArray();
        var instruments = await dbContext.Instruments
            .AsNoTracking()
            .Where(item => instrumentIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id);
        var cartItems = await dbContext.CartItems
            .Where(item => item.UserId == userId)
            .ToDictionaryAsync(item => item.InstrumentId);

        foreach (var (instrumentId, guestItem) in state.Items)
        {
            if (guestItem.Quantity <= 0 || !instruments.TryGetValue(instrumentId, out var instrument))
            {
                continue;
            }

            var selectedVariation = string.IsNullOrWhiteSpace(guestItem.SelectedVariation)
                ? "Standard / Solo"
                : guestItem.SelectedVariation[..Math.Min(guestItem.SelectedVariation.Length, 128)];
            if (cartItems.TryGetValue(instrumentId, out var existingItem))
            {
                var mergedQuantity = existingItem.Quantity + guestItem.Quantity;
                existingItem.Quantity = instrument.StockQuantity > 0
                    ? Math.Min(mergedQuantity, instrument.StockQuantity)
                    : mergedQuantity;
                existingItem.IsSelected |= guestItem.IsSelected;
                existingItem.SelectedVariation = selectedVariation;
            }
            else
            {
                var mergedQuantity = instrument.StockQuantity > 0
                    ? Math.Min(guestItem.Quantity, instrument.StockQuantity)
                    : guestItem.Quantity;
                dbContext.CartItems.Add(new CartItem
                {
                    UserId = userId,
                    InstrumentId = instrumentId,
                    Quantity = mergedQuantity,
                    SelectedVariation = selectedVariation,
                    IsSelected = guestItem.IsSelected,
                    UnitPriceAtAdd = guestItem.UnitPriceAtAdd >= 0
                        ? guestItem.UnitPriceAtAdd
                        : instrument.Price
                });
            }
        }

        if (!string.IsNullOrWhiteSpace(state.VoucherCode))
        {
            var code = state.VoucherCode.Trim().ToUpperInvariant();
            var voucher = await dbContext.Vouchers.FirstOrDefaultAsync(item =>
                item.Code == code
                && item.IsActive
                && (!item.StartsAt.HasValue || item.StartsAt <= DateTime.UtcNow)
                && (!item.ExpiresAt.HasValue || item.ExpiresAt > DateTime.UtcNow));
            if (voucher is not null)
            {
                var userVoucher = await dbContext.UserVouchers
                    .FirstOrDefaultAsync(item => item.UserId == userId && item.VoucherId == voucher.Id);
                if (userVoucher?.RedeemedAt is null)
                {
                    var appliedVouchers = await dbContext.UserVouchers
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
                        dbContext.UserVouchers.Add(userVoucher);
                    }

                    userVoucher.IsApplied = true;
                    userVoucher.AppliedAt = DateTime.UtcNow;
                }
            }
        }

        await dbContext.SaveChangesAsync();
        await transaction.CommitAsync();
        Clear(httpContext);
    }
}

public sealed class GuestCartState
{
    public Dictionary<int, GuestCartItem> Items { get; set; } = [];
    public string VoucherCode { get; set; } = string.Empty;
}

public sealed class GuestCartItem
{
    public int Quantity { get; set; }
    public string SelectedVariation { get; set; } = "Standard / Solo";
    public bool IsSelected { get; set; } = true;
    public decimal UnitPriceAtAdd { get; set; }
}
