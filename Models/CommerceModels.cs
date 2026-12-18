using System.ComponentModel.DataAnnotations;

namespace TuneCartASP.Models;

public class Instrument
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    [MaxLength(128)]
    public string Brand { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public decimal? OriginalPrice { get; set; }
    public int DiscountPercent { get; set; } = 0;
    [MaxLength(20)]
    public string ListingMode { get; set; } = InstrumentListingModes.SaleAndRent;
    public decimal? DailyRentalRate { get; set; }
    public string? WarrantyInfo { get; set; } = "1 Year Local Store Warranty";
    public string? SpecificationsJson { get; set; }
    public int StockQuantity { get; set; }
    public string ImageUrl { get; set; } = "/images/placeholder-instrument.svg";
    public string SecondaryImagesJson { get; set; } = "[]";

    public ICollection<InstrumentReservation> Reservations { get; set; } = new List<InstrumentReservation>();
    public ICollection<InstrumentReview> Reviews { get; set; } = new List<InstrumentReview>();
}

public static class InstrumentListingModes
{
    public const string SaleOnly = "SaleOnly";
    public const string RentOnly = "RentOnly";
    public const string SaleAndRent = "SaleAndRent";

    public static bool IsValid(string? listingMode) =>
        listingMode is SaleOnly or RentOnly or SaleAndRent;
}

public class InstrumentReview
{
    public int Id { get; set; }
    public int InstrumentId { get; set; }
    [MaxLength(255)]
    public string CustomerId { get; set; } = string.Empty;
    [MaxLength(256)]
    public string CustomerName { get; set; } = string.Empty;
    [Range(1, 5)]
    public int Rating { get; set; }
    [MaxLength(32)]
    public string? ProductQuality { get; set; }
    [MaxLength(32)]
    public string? ValueForMoney { get; set; }
    [MaxLength(2000)]
    public string Comment { get; set; } = string.Empty;
    public bool IsVerifiedPurchase { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Instrument? Instrument { get; set; }
}

public class InstrumentReservation
{
    public int Id { get; set; }
    public int InstrumentId { get; set; }
    public string CustomerId { get; set; } = string.Empty;
    public DateTime ReservationDate { get; set; }
    public DateTime? PickupDate { get; set; }
    public DateTime? ReturnDate { get; set; }
    public decimal TotalFee { get; set; }
    [MaxLength(500)]
    public string? Notes { get; set; }
    public string Status { get; set; } = string.Empty;

    public Instrument? Instrument { get; set; }
}

public class SalesTransaction
{
    public int Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public string CustomerId { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public DateTime TransactionDate { get; set; }
    [MaxLength(32)]
    public string PaymentMethod { get; set; } = "Cash on Delivery / Store Pickup";
    [MaxLength(64)]
    public string FulfillmentMethod { get; set; } = "Store Pickup";
    [MaxLength(32)]
    public string Status { get; set; } = "Completed";
    public decimal ProtectionAmount { get; set; }
    public decimal ShippingAmount { get; set; }
    [MaxLength(256)]
    public string RecipientName { get; set; } = string.Empty;
    [MaxLength(32)]
    public string MobileNumber { get; set; } = string.Empty;
    [MaxLength(512)]
    public string Address { get; set; } = string.Empty;
    [MaxLength(500)]
    public string StoreMessage { get; set; } = string.Empty;
    public bool RequestBirInvoice { get; set; }
    [MaxLength(256)]
    public string RegisteredName { get; set; } = string.Empty;
    [MaxLength(32)]
    public string Tin { get; set; } = string.Empty;
    [MaxLength(64)]
    public string VoucherCode { get; set; } = string.Empty;
    public decimal VoucherDiscount { get; set; }
    public ICollection<SalesItem> Items { get; set; } = new List<SalesItem>();
    public ICollection<UserVoucher> VoucherRedemptions { get; set; } = new List<UserVoucher>();
}

public class SalesItem
{
    public int Id { get; set; }
    public int SalesTransactionId { get; set; }
    public int InstrumentId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    public Instrument? Instrument { get; set; }
    public SalesTransaction? SalesTransaction { get; set; }
}

public class CartItem
{
    public int Id { get; set; }
    [MaxLength(255)]
    public string UserId { get; set; } = string.Empty;
    public int InstrumentId { get; set; }
    public int Quantity { get; set; }
    [MaxLength(128)]
    public string SelectedVariation { get; set; } = "Standard / Solo";
    public bool IsSelected { get; set; } = true;
    public decimal UnitPriceAtAdd { get; set; }

    public Instrument? Instrument { get; set; }
}

public class SavedInstrument
{
    public int Id { get; set; }
    [MaxLength(255)]
    public string UserId { get; set; } = string.Empty;
    public int InstrumentId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Instrument? Instrument { get; set; }
}

public class Voucher
{
    public int Id { get; set; }
    [Required, MaxLength(64)]
    public string Code { get; set; } = string.Empty;
    [Required, MaxLength(128)]
    public string Name { get; set; } = string.Empty;
    [MaxLength(512)]
    public string Description { get; set; } = string.Empty;
    [Required, MaxLength(16)]
    public string Scope { get; set; } = "Platform";
    [Required, MaxLength(24)]
    public string DiscountType { get; set; } = "Fixed";
    public decimal DiscountValue { get; set; }
    public decimal MinimumSpend { get; set; }
    public decimal? MaximumDiscount { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? StartsAt { get; set; }
    public DateTime? ExpiresAt { get; set; }

    public ICollection<UserVoucher> UserVouchers { get; set; } = new List<UserVoucher>();
}

public class UserVoucher
{
    public int Id { get; set; }
    [MaxLength(255)]
    public string UserId { get; set; } = string.Empty;
    public int VoucherId { get; set; }
    public bool IsApplied { get; set; }
    public DateTime AppliedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RedeemedAt { get; set; }
    public int? SalesTransactionId { get; set; }

    public Voucher? Voucher { get; set; }
    public SalesTransaction? SalesTransaction { get; set; }
}

public static class VoucherScopes
{
    public const string Store = "Store";
    public const string Platform = "Platform";
}

public static class VoucherDiscountTypes
{
    public const string Fixed = "Fixed";
    public const string Percent = "Percent";
    public const string FreeShipping = "FreeShipping";
}

public class StudioRoom
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal HourlyRate { get; set; }
    public string? ImagePath { get; set; }
    public ICollection<StudioBooking> Bookings { get; set; } = new List<StudioBooking>();
}

public class StudioBooking
{
    public int Id { get; set; }
    public int StudioRoomId { get; set; }
    public string CustomerId { get; set; } = string.Empty;
    public DateTime BookingDate { get; set; }
    public string TimeSlot { get; set; } = string.Empty;
    [MaxLength(500)]
    public string? Notes { get; set; }
    public string Status { get; set; } = string.Empty;
    public string ReferenceCode { get; set; } = string.Empty;
    public decimal TotalFee { get; set; }

    public StudioRoom? StudioRoom { get; set; }
}

public class SavedStudio
{
    public int Id { get; set; }
    [Required]
    public string CustomerId { get; set; } = string.Empty;
    public int StudioRoomId { get; set; }
    public DateTime SavedAt { get; set; } = DateTime.UtcNow;

    public StudioRoom? StudioRoom { get; set; }
}
