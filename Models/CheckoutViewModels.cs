using System.ComponentModel.DataAnnotations;

namespace TuneCartASP.Models;

public sealed class CheckoutViewModel
{
    public IReadOnlyList<CartItemViewModel> Items { get; init; } = [];
    public string VoucherCode { get; init; } = string.Empty;
    public string VoucherName { get; init; } = string.Empty;
    public string VoucherDiscountType { get; init; } = string.Empty;
    public decimal VoucherValue { get; init; }
    public decimal VoucherMinimumSpend { get; init; }
    public decimal? VoucherMaximumDiscount { get; init; }
    public decimal VoucherDiscount { get; init; }
    public string RecipientName { get; init; } = string.Empty;
    public string MobileNumber { get; init; } = string.Empty;
    public string Address { get; init; } = string.Empty;
    public bool IsStorePickup { get; init; } = true;
    public decimal MerchandiseSubtotal => Items.Sum(item => item.Instrument.Price * item.Quantity);
    public decimal ProtectionSubtotal { get; init; }
    public decimal ShippingSubtotal => IsStorePickup ? 0 : 58;
    public decimal TotalPayment => Math.Max(
        0m,
        MerchandiseSubtotal + ProtectionSubtotal + ShippingSubtotal - VoucherDiscount);
}

public sealed class CheckoutInputModel
{
    [Required]
    [StringLength(256, MinimumLength = 2)]
    public string RecipientName { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^(\+63\d{10}|09\d{9})$", ErrorMessage = "Enter a valid Philippine mobile number.")]
    [StringLength(13)]
    public string MobileNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(512, MinimumLength = 5)]
    public string Address { get; set; } = string.Empty;

    [Required]
    [StringLength(64)]
    [RegularExpression(@"^(Store Pickup|Calapan & Oriental Mindoro Delivery)$")]
    public string FulfillmentMethod { get; set; } = "Store Pickup";

    public bool ProtectionEnabled { get; set; }
    [StringLength(500)]
    public string? MessageForStore { get; set; }

    public bool RequestBirInvoice { get; set; }
    [StringLength(256)]
    public string? RegisteredName { get; set; }
    [StringLength(32)]
    public string? Tin { get; set; }

    [Required]
    [RegularExpression(@"^(GCash|Maya|BPI Bank Transfer|Cash on Delivery / Store Pickup)$")]
    public string PaymentMethod { get; set; } = "Cash on Delivery / Store Pickup";

}
