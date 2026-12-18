using System.ComponentModel.DataAnnotations;

namespace TuneCartASP.Models;

public sealed class InstrumentDetailsViewModel
{
    public Instrument Instrument { get; init; } = new();
    public bool IsSaved { get; init; }
    public int SoldCount { get; init; }
    public double AverageRating { get; init; }
    public int ReviewCount { get; init; }
    public IReadOnlyList<InstrumentReview> Reviews { get; init; } = [];
    public IReadOnlyList<RelatedInstrumentViewModel> RelatedInstruments { get; init; } = [];
    public IReadOnlyDictionary<string, string> Specifications { get; init; } = new Dictionary<string, string>();
}

public sealed class RelatedInstrumentViewModel
{
    public Instrument Instrument { get; init; } = new();
    public int SoldCount { get; init; }
    public int ReviewCount { get; init; }
    public double AverageRating { get; init; }
}

public sealed class InstrumentRatingSummary
{
    public int InstrumentId { get; init; }
    public int ReviewCount { get; init; }
    public double AverageRating { get; init; }
}

public sealed class InstrumentReviewInputModel
{
    public int InstrumentId { get; set; }

    [Range(1, 5)]
    public int Rating { get; set; }

    [Required]
    [RegularExpression("^(Excellent|Very Good|Good|Fair|Poor)$")]
    public string ProductQuality { get; set; } = "Excellent";

    [Required]
    [RegularExpression("^(Great value|Good value|Fair|Not worth the price)$")]
    public string ValueForMoney { get; set; } = "Great value";

    [Required]
    [StringLength(2000, MinimumLength = 3)]
    public string Comment { get; set; } = string.Empty;
}

public sealed class CartItemViewModel
{
    public Instrument Instrument { get; init; } = new();
    public int Quantity { get; init; }
    public string SelectedVariation { get; init; } = "Standard / Solo";
    public bool IsSelected { get; init; } = true;
    public decimal UnitPriceAtAdd { get; init; }
}

public sealed class CartViewModel
{
    public IReadOnlyList<CartItemViewModel> Items { get; init; } = [];
    public IReadOnlyList<Instrument> RecommendedInstruments { get; init; } = [];
    public IReadOnlyList<Instrument> SavedInstruments { get; init; } = [];
    public IReadOnlyList<Voucher> AvailableVouchers { get; init; } = [];
    public string AppliedVoucherCode { get; init; } = string.Empty;
    public decimal Total => Items.Sum(item => item.Instrument.Price * item.Quantity);
    public int ItemCount => Items.Sum(item => item.Quantity);
}
